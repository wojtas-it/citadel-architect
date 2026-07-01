using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Recovery loop for injured settlers (Phase 4.1 — D-01/D-02/D-03/D-04). Mirrors the
/// manager-per-concern layout of this project (PopulationManager / DayNightCycle /
/// ResourceManager are all singletons in Assets/Scripts/Core with an Awake guard).
///
/// Dependency direction (clean): HealingManager DEPENDS ON PopulationManager (reads the
/// injured count, calls ReturnHealed at 100%), on DayNightCycle (healing tempo in in-game
/// days), and on HospitalBuilding (patient/worker slots). PopulationManager stays unaware
/// of healing.
///
/// MODEL (recommended defaults — all tunable SerializeField, balance is Phase 13):
///   * Each injured settler is a lightweight <see cref="Patient"/> record (NOT a grid Unit —
///     it died/was Destroyed in Phase 3; Phase 4 only tracks a count). progress01 runs 0->1.
///   * Healing accrues CONTINUOUSLY in day-units (D-02 discretion = also at night):
///     progress01 += ratePerDay * Time.deltaTime / dayLengthSeconds. Because Time.deltaTime
///     is 0 at Time.timeScale == 0, healing pauses for free (like every other system here).
///   * Home rate = 0.5/day (-> 2 days). Hospital rate = 1.0/day (-> 1 day, exactly 2x).
///   * Szpital exposes 2 patient slots + 1 worker slot. No worker assigned -> in-hospital
///     patients heal only at HOME rate (no 2x bonus, D-03 recommended gate). With N Szpitals
///     total slots = sum of their patientSlots.
///   * D-04 transfer: when a hospital slot frees (patient healed/left OR a Szpital registered),
///     the home patient CLOSEST to healed (max progress01) enters it KEEPING its progress01,
///     and from then heals 2x. Demolishing a Szpital demotes its in-hospital patients back to
///     home rate, keeping progress01 (no progress ever lost).
///   * At progress01 >= 1: remove the Patient AND call PopulationManager.ReturnHealed() exactly
///     once (single source of truth — never double counts the injured counter).
///
/// Source of new patients: subscribes to Unit.OnUnitDied (the same Phase-4 death->injured
/// source PopulationManager uses) — one event per injury, carrying the role. A defensive
/// reconciliation in Update also creates a Patient if PopulationManager.Injured ever exceeds
/// our patient list (poll fallback, e.g. if an injury is registered through another path),
/// so the patient list never under-counts the injured counter.
///
/// The HealingManager GameObject + dayLengthSeconds are authored by a human in the Editor
/// (see 04.1-MANUAL-CHECKLIST.md). All scene refs are null-safe.
/// </summary>
public class HealingManager : MonoBehaviour
{
    public static HealingManager Instance { get; private set; }

    /// <summary>One injured settler healing toward 100%. Plain C# class held in a List.</summary>
    private class Patient
    {
        public float progress01;   // 0..1 healing progress
        public bool inHospital;    // true => occupies a hospital patient slot
        public int registeredDay;  // DayNumber when injured (FIFO / longest-wait alternative)
        public WorkerRole role;    // origin role (informational; everyone returns to the free pool)
    }

    [Header("Healing tempo (placeholders — balans Phase 13)")]
    [Tooltip("Fallback długości 'dnia leczenia' w sekundach (użyte TYLKO gdy brak DayNightCycle). Normalnie HealingManager czyta DayNightCycle.FullDayLength w runtime. Domyślnie 180 (=dayDuration 150 + nightDuration 30).")]
    [SerializeField] private float dayLengthSeconds = 180f;

    /// <summary>
    /// BAL-01: single source of truth for the "heal day" length. Prefer the live DayNightCycle
    /// value so rebalancing day/night durations also rescales healing; fall back to the serialized
    /// dayLengthSeconds only when no DayNightCycle exists in the scene.
    /// </summary>
    private float HealDayLength =>
        DayNightCycle.Instance != null ? DayNightCycle.Instance.FullDayLength : dayLengthSeconds;

    [Tooltip("Tempo leczenia w domu (progres/dzień). 0.5 => 2 dni do pełni.")]
    [SerializeField] private float homeRatePerDay = 0.5f;

    [Tooltip("Tempo leczenia w Szpitalu z przypisanym pracownikiem (progres/dzień). 1.0 => 1 dzień (dokładnie 2x dom).")]
    [SerializeField] private float hospitalRatePerDay = 1.0f;

    [Tooltip("Czy szpital BEZ przypisanego pracownika daje bonus 2x. false (zalecane) = bez pracownika leczy tylko w tempie domowym.")]
    [SerializeField] private bool allowBonusWithoutWorker = false;

    [Tooltip("Mnożnik tempa leczenia rannych BEZ wolnego łóżka w Domu (bezdomni). 0.5 => 2x wolniej niż w domu.")]
    [SerializeField] private float homelessRateMultiplier = 0.5f;

    // === Runtime state ===
    private readonly List<Patient> patients = new List<Patient>();
    private readonly List<HospitalBuilding> hospitals = new List<HospitalBuilding>();

    /// <summary>Fired whenever the patient set or progress meaningfully changes (HUD hook).</summary>
    public event Action OnHealingChanged;

    // === Public read API (HUD — HealingDisplay) ===
    public int TotalInjured => patients.Count;
    public int InHospitalCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < patients.Count; i++) if (patients[i].inHospital) n++;
            return n;
        }
    }
    public int AtHomeCount => patients.Count - InHospitalCount;

    /// <summary>Ranni leczeni w tempie SPOWOLNIONYM (brak wolnego lozka w Domu = bezdomni). Do HUD. Cache z TickHealing.</summary>
    public int HomelessInTreatment => cachedHomeless;
    private int cachedHomeless = 0;

    /// <summary>Total hospital patient slots across all registered Szpitals (sum of patientSlots).</summary>
    public int TotalHospitalSlots
    {
        get
        {
            int n = 0;
            for (int i = 0; i < hospitals.Count; i++) if (hospitals[i] != null) n += hospitals[i].PatientSlots;
            return n;
        }
    }

    /// <summary>Read-only snapshot of each patient's progress (0..1) — optional HUD detail.</summary>
    public IEnumerable<float> PatientProgress
    {
        get { for (int i = 0; i < patients.Count; i++) yield return patients[i].progress01; }
    }

    /// <summary>Gdzie leczy sie pacjent (do HUD).</summary>
    public enum HealLocation { Hospital, Home, Homeless }

    /// <summary>Migawka jednego pacjenta dla HUD (postep + miejsce + ile sekund gry do wyleczenia).</summary>
    public struct PatientInfo
    {
        public float progress01;
        public HealLocation location;
        public float remainingSeconds;
    }

    /// <summary>
    /// Per-pacjent migawka dla panelu leczenia (Szpital/Dom). Odwzorowuje DOKLADNIE logike tempa z TickHealing
    /// (szpital z obsluga 2x / dom / bezdomny 2x wolniej), wiec pokazany czas zgadza sie z faktycznym leczeniem.
    /// </summary>
    public List<PatientInfo> GetPatientInfos()
    {
        var list = new List<PatientInfo>(patients.Count);
        float dayLen = HealDayLength;
        bool staffed = IsAnyHospitalStaffed();
        int homeBeds = CountFreeHousing();
        int homeUsed = 0;

        for (int i = 0; i < patients.Count; i++)
        {
            Patient p = patients[i];
            float rate;
            HealLocation loc;

            if (p.inHospital && (staffed || allowBonusWithoutWorker)) { rate = hospitalRatePerDay; loc = HealLocation.Hospital; }
            else if (p.inHospital)                                    { rate = homeRatePerDay;     loc = HealLocation.Hospital; }
            else if (homeUsed < homeBeds)                             { rate = homeRatePerDay;     loc = HealLocation.Home; homeUsed++; }
            else                                                      { rate = homeRatePerDay * homelessRateMultiplier; loc = HealLocation.Homeless; }

            float remDays = rate > 0f ? (1f - p.progress01) / rate : 999f;
            list.Add(new PatientInfo { progress01 = p.progress01, location = loc, remainingSeconds = remDays * dayLen });
        }
        return list;
    }

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void OnEnable()
    {
        // Same death->injured source PopulationManager subscribes to (Pitfall-4 symmetric +=/-=).
        Unit.OnUnitDied += HandleUnitInjured;
    }

    void OnDisable()
    {
        Unit.OnUnitDied -= HandleUnitInjured;
    }

    // === Patient registration (DEPENDENCY #1/#2 reconciled to Unit.OnUnitDied) ===

    private void HandleUnitInjured(WorkerRole role)
    {
        AddPatient(role);
        string kto = role == WorkerRole.Warrior ? "Wojownik" : "Osadnik";
        bool hospital = TotalHospitalSlots > 0 && InHospitalCount <= TotalHospitalSlots;
        NotificationBanner.Show($"{kto} ranny — trafia na leczenie ({(hospital ? "szpital" : "dom")}).",
            NotificationBanner.Bad);
    }

    private void AddPatient(WorkerRole role)
    {
        int day = DayNightCycle.Instance != null ? DayNightCycle.Instance.DayNumber : 0;
        patients.Add(new Patient { progress01 = 0f, inHospital = false, registeredDay = day, role = role });
        FillHospitalSlots();   // a new home patient may slot straight into a free hospital bed
        OnHealingChanged?.Invoke();
    }

    void Update()
    {
        // Defensive reconciliation (poll fallback, DEPENDENCY #2): if the Phase-4 injured counter
        // ever exceeds our patient list (an injury arrived through a path we didn't observe), create
        // the missing patients so the list never under-counts. Never the other direction — we own
        // returning healed patients and decrement the counter ourselves (no double count).
        PopulationManager pm = PopulationManager.Instance;
        if (pm != null)
        {
            while (patients.Count < pm.Injured)
                AddPatient(WorkerRole.Worker);   // role unknown via poll → default Worker (informational only)
        }

        TickHealing();
    }

    private void TickHealing()
    {
        if (patients.Count == 0) { cachedHomeless = 0; return; }
        float dayLen = HealDayLength;         // BAL-01: live DayNightCycle length (or serialized fallback)
        if (dayLen <= 0f) return;             // guard against divide-by-zero / misconfig

        float dt = Time.deltaTime;            // 0 while paused (timeScale == 0) → natural pause
        if (dt <= 0f) return;

        bool hospitalStaffed = IsAnyHospitalStaffed();
        int homeBeds = CountFreeHousing();    // wolne lozka w Domach dla rannych poza szpitalem
        int homeUsed = 0;
        int homeless = 0;
        bool anyHealed = false;

        // Iterate backwards so we can remove healed patients in place.
        for (int i = patients.Count - 1; i >= 0; i--)
        {
            Patient p = patients[i];

            // Tempo leczenia wg miejsca: szpital (z obsluga) 2x > Dom (wolne lozko) > bezdomny (2x wolniej niz Dom).
            float ratePerDay;
            if (p.inHospital && (hospitalStaffed || allowBonusWithoutWorker))
                ratePerDay = hospitalRatePerDay;                          // szpital obsadzony
            else if (p.inHospital)
                ratePerDay = homeRatePerDay;                             // szpital bez pracownika -> tempo domowe (D-03)
            else if (homeUsed < homeBeds)
            {
                ratePerDay = homeRatePerDay;                             // ranny ma wolne lozko w Domu
                homeUsed++;
            }
            else
            {
                ratePerDay = homeRatePerDay * homelessRateMultiplier;    // BEZDOMNY: 2x wolniej
                homeless++;
            }

            p.progress01 += ratePerDay * dt / dayLen;

            if (p.progress01 >= 1f)
            {
                p.progress01 = 1f;
                patients.RemoveAt(i);
                // Single source of truth: return to free pool + decrement injured counter in ONE call.
                if (PopulationManager.Instance != null)
                    PopulationManager.Instance.ReturnHealed();
                // Wracaja DO SWOJEJ ROLI: byl wojownikiem -> wroc jako WOJOWNIK (re-rekrutacja do Koszar z wolnym
                // slotem; zuzywa te wlasnie zwrocona populacje -> garnizon Warrior znowu na mapie). Brak slotu
                // Koszar (np. rozebrane) -> zostaje cywilem w wolnej puli. Workerzy wracaja do puli (FillWorkplaces
                // w SettlerRegistry sam odsyla ich do nieobsadzonych slotow produkcji).
                if (p.role == WorkerRole.Warrior)
                    TryReturnAsWarrior();
                anyHealed = true;
            }
        }

        cachedHomeless = homeless;

        if (anyHealed)
        {
            FillHospitalSlots();   // a freed bed pulls in the next home patient (D-04 transfer)
            OnHealingChanged?.Invoke();
        }
    }

    /// <summary>
    /// Wolne miejsca mieszkalne (Domy) dostepne dla rannych POZA szpitalem = sum Building.HousingFree.
    /// Ranni bez wolnego lozka lecza sie 2x wolniej (homelessRateMultiplier). Liczone raz na tick (gdy sa ranni).
    /// </summary>
    private int CountFreeHousing()
    {
        int free = 0;
        Building[] all = UnityEngine.Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
            if (all[i] != null) free += all[i].HousingFree;
        return free;
    }

    /// <summary>
    /// D-03 gate helper: is ANY registered Szpital staffed (worker assigned)? With multiple Szpitals
    /// this is a simplification — a single staffed Szpital boosts all in-hospital beds. Acceptable for
    /// the simplest test path (1 Szpital); per-bed staffing is a Phase-13 refinement if needed.
    /// </summary>
    private bool IsAnyHospitalStaffed()
    {
        for (int i = 0; i < hospitals.Count; i++)
            if (hospitals[i] != null && hospitals[i].HasWorker) return true;
        return false;
    }

    /// <summary>
    /// Wyleczony WOJOWNIK wraca do swojej roli: znajdz Koszary z wolnym slotem i re-rekrutuj (AssignOne zuzywa
    /// te wlasnie zwrocona przez ReturnHealed populacje i wystawia garnizon Warrior z powrotem). Pierwsze pasujace
    /// Koszary. Brak wolnego slotu (np. rozebrane Koszary) -> osadnik zostaje cywilem w wolnej puli (fallback).
    /// </summary>
    private void TryReturnAsWarrior()
    {
        WorkerSlots[] all = UnityEngine.Object.FindObjectsByType<WorkerSlots>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            WorkerSlots ws = all[i];
            if (ws == null || ws.role != WorkerRole.Warrior) continue;
            if (ws.CanAssign) { ws.AssignOne(); return; }
        }
        // brak wolnego slotu Koszar -> zostaje cywilem (juz w wolnej puli po ReturnHealed)
    }

    // === Hospital registration + slot management / transfer (D-04) ===

    public void RegisterHospital(HospitalBuilding hospital)
    {
        if (hospital == null || hospitals.Contains(hospital)) return;
        hospitals.Add(hospital);
        FillHospitalSlots();   // newly built Szpital pulls home patients into its beds
        OnHealingChanged?.Invoke();
        Debug.Log($"Szpital zarejestrowany (sloty pacjentów razem: {TotalHospitalSlots}).");
    }

    public void UnregisterHospital(HospitalBuilding hospital)
    {
        if (hospital == null || !hospitals.Contains(hospital)) return;
        hospitals.Remove(hospital);

        // Demote any patients beyond the new (reduced) capacity back to home rate, keeping progress01.
        // We don't track which patient was in which Szpital, so we simply trim the in-hospital set to
        // the new TotalHospitalSlots. No progress is ever lost (only the rate changes).
        EnforceHospitalCapacity();
        OnHealingChanged?.Invoke();
        Debug.Log($"Szpital wyrejestrowany (sloty pacjentów razem: {TotalHospitalSlots}). Pacjenci ponad pojemność wracają do tempa domowego (zachowują %).");
    }

    /// <summary>
    /// D-04 promotion: while there are free hospital beds and home patients still healing, move the
    /// home patient CLOSEST to healed (max progress01) into a bed, keeping its progress01. Recommended
    /// priority = closest-to-healed (colony gets a worker back soonest); FIFO (min registeredDay) is
    /// the documented alternative.
    /// </summary>
    private void FillHospitalSlots()
    {
        int slots = TotalHospitalSlots;
        if (slots <= 0) return;

        while (InHospitalCount < slots)
        {
            Patient best = null;
            for (int i = 0; i < patients.Count; i++)
            {
                Patient p = patients[i];
                if (p.inHospital || p.progress01 >= 1f) continue;
                if (best == null || p.progress01 > best.progress01)
                    best = p;
            }

            if (best == null) break;   // no eligible home patient
            best.inHospital = true;
        }
    }

    /// <summary>
    /// Keep the invariant InHospitalCount &lt;= TotalHospitalSlots after a Szpital is removed. Demote
    /// the LEAST-progressed in-hospital patients first (they lose the bonus, the closest-to-healed keep
    /// their beds). progress01 is preserved on demotion.
    /// </summary>
    private void EnforceHospitalCapacity()
    {
        int slots = TotalHospitalSlots;

        while (InHospitalCount > slots)
        {
            Patient worst = null;
            for (int i = 0; i < patients.Count; i++)
            {
                Patient p = patients[i];
                if (!p.inHospital) continue;
                if (worst == null || p.progress01 < worst.progress01)
                    worst = p;
            }

            if (worst == null) break;
            worst.inHospital = false;   // back to home rate, keeps progress01
        }
    }
}
