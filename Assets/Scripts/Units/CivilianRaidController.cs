using UnityEngine;

/// <summary>
/// Phase 6 (06-01) — warstwa zachowan CYWILI podczas Najazdu (DEF-04/05/06/07). Lekki singleton
/// MonoBehaviour w scenie (obok PopulationManager/GameEventSystem). Steruje CALA grupa cywili jako
/// spojny stan; pojedynczy cywil ma tylko atomowe operacje (Civilian.HideFromRaid/EndHide/MakeDefender/
/// EndDefend). Sam raid (spawn wrogow, koniec) zyje w RaidEvent (Phase 5) — tutaj TYLKO reakcja cywili.
///
/// State-machine (RESEARCH §2):
///   Idle --raid start--&gt; (CountLivingWarriors&gt;=1 ? Hiding : Defending)
///   Hiding --ostatni wojownik padl (DEF-06)--&gt; Defending
///   (Hiding|Defending) --raid end--&gt; Returning --&gt; Idle
///
/// Trigger liczony z UnitRegistry.CountLivingWarriors() (NIE z pozycji) — martwi/zywi automatycznie
/// odzwierciedleni. Hook start/end: GameEventSystem.OnEventStarted/OnEventEnded + filtr IsActive&lt;RaidEvent&gt;()
/// (wariant A z RESEARCH §3.2 — GameEventSystem wystawia te eventy + IsActive&lt;T&gt;). Idempotentny (guard po
/// state); po OnRaidEnd zawsze wraca do Idle.
///
/// Phase 6 NIE dotyka arytmetyki populacji — smierc cywila idzie wylacznie sciezka Unit.Die()-&gt;OnUnitDied
/// (Phase 4.1). Produkcja pauzuje przez guard IsActive&lt;RaidEvent&gt;() w ProductionBuilding (DEF-04).
/// </summary>
public class CivilianRaidController : MonoBehaviour
{
    public static CivilianRaidController Instance { get; private set; }

    public enum CivState { Idle, Hiding, Defending, Returning }

    /// <summary>Aktualny stan warstwy cywili. Read-only dla debug/UI.</summary>
    public CivState State { get; private set; } = CivState.Idle;

    [Header("DEF-06 monitor (przelaczenie hide->defend gdy padnie ostatni wojownik)")]
    [Tooltip("Co ile sekund sprawdzać liczbę żywych wojowników w trakcie raidu. NIE per-frame (NFR).")]
    [SerializeField] private float warriorPollInterval = 0.35f;

    // Poprzednia liczba zywych wojownikow (do wykrycia spadku do 0 w trakcie raidu — DEF-06).
    private int prevWarriors;
    private float pollTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        // Subskrybuj START/END zdarzen. UWAGA: GameEventSystem.OnEventStarted/OnEventEnded to PARAMETROWE
        // (Action bez argumentu) — handler NIE dostaje typu zdarzenia, wiec filtrujemy przez IsActive<RaidEvent>()
        // + wlasny stan (EVT-06 gwarantuje co najwyzej jedno aktywne zdarzenie, wiec rozroznienie jest pewne).
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted += HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded   += HandleEventEnded;
        }
    }

    private void OnDisable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted -= HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded   -= HandleEventEnded;
        }
    }

    // === Hooki zdarzen (wariant A) — filtr przez IsActive<RaidEvent>() + wlasny stan ===

    private void HandleEventStarted()
    {
        // Zdarzenie wystartowalo. Jesli to Najazd (IsActive) i jeszcze nie reagujemy (Idle) -> raid start.
        // Susza/inne zdarzenia: IsActive<RaidEvent>() == false -> ignorujemy.
        if (State == CivState.Idle &&
            GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>())
            OnRaidStart();
    }

    private void HandleEventEnded()
    {
        // Zdarzenie sie skonczylo. EndEventInternal usuwa je z dict PRZED OnEventEnded, wiec tu juz
        // IsActive<RaidEvent>()==false. Jesli reagowalismy na raid (State != Idle) a Najazd nie jest juz
        // aktywny -> to wlasnie Najazd sie zakonczyl (EVT-06: pojedyncze zdarzenie -> brak pomylki z Susza).
        if (State != CivState.Idle &&
            GameEventSystem.Instance != null && !GameEventSystem.Instance.IsActive<RaidEvent>())
            OnRaidEnd();
    }

    // === Wejscie/koniec raidu (publiczne — takze fallback wariant B, gdyby ktos wolal recznie) ===

    /// <summary>Raid start: &gt;=1 zywy wojownik -&gt; HIDE (DEF-04); 0 wojownikow -&gt; DEFEND (DEF-05).</summary>
    public void OnRaidStart()
    {
        // Idempotencja: jesli juz w trakcie reakcji na raid, nie restartuj.
        if (State != CivState.Idle) return;

        prevWarriors = UnitRegistry.CountLivingWarriors();
        pollTimer = warriorPollInterval;

        Debug.Log($"CivRaid: start najazdu — żywych wojowników={prevWarriors} -> {(prevWarriors >= 1 ? "HIDE" : "DEFEND")}");

        if (prevWarriors >= 1) EnterHiding();   // DEF-04
        else                   EnterDefending(); // DEF-05
    }

    /// <summary>Raid end: schowani wracaja do pracy; ocalali obroncy wracaja na stanowiska; -&gt; Idle.</summary>
    public void OnRaidEnd()
    {
        if (State == CivState.Hiding)    EndHideAll();
        if (State == CivState.Defending) ReturnDefendersAll();

        State = CivState.Idle;
    }

    private void Update()
    {
        // Monitor w trakcie raidu — JEDNOKIERUNKOWY (DEF-06): gdy padnie OSTATNI wojownik (w==0), schowani
        // cywile wychodza bronic. Throttled (nie per-frame). NIE zawracamy ich z powrotem do chowania, gdy
        // wojownik wroci w trakcie (np. wyleczony / zrekrutowany): cywil SPIETY W MELEE jest zamrozony przez
        // Unit.CombatTick i nie da sie go bezpiecznie odeslac do domu -> skutkowalo bugiem "reszta sie schowala
        // a jeden utknal w walce". Raz w obronie (0 wojownikow) cywile walcza do konca raidu. Decyzja startowa
        // (hide vs defend) zostaje w OnRaidStart wg liczby zywych wojownikow.
        if (State != CivState.Hiding) return;   // tylko schowani moga przejsc w obrone; broniacy walcza do konca raidu
        if (GameEventSystem.Instance == null || !GameEventSystem.Instance.IsActive<RaidEvent>()) return;

        pollTimer -= Time.deltaTime;
        if (pollTimer > 0f) return;
        pollTimer = warriorPollInterval;

        int w = UnitRegistry.CountLivingWarriors();
        if (w == 0)
            EnterDefending();   // DEF-06: ostatni wojownik padl -> cywile wychodza bronic (jednokierunkowo)
        prevWarriors = w;
    }

    // === Przejscia stanow ===

    /// <summary>
    /// HIDE (DEF-04): wszyscy zywi cywile -&gt; do Domow (bezdomni -&gt; fallback przy Cytadeli = ucieczka w
    /// stronę bronionego rdzenia). Produkcja pauzuje (ProductionBuilding guard). Obsluguje tez przelaczenie
    /// Defending-&gt;Hiding: cywil ktory wlasnie bronil najpierw zdejmuje AI obrony (EndDefend), potem sie chowa.
    /// </summary>
    private void EnterHiding()
    {
        var settlers = SettlerRegistry.Instance?.Settlers;
        if (settlers != null)
        {
            // Kopia-bezpieczna iteracja: HideFromRaid wydaje GoTo (re-path) ale NIE modyfikuje listy osadnikow.
            for (int i = 0; i < settlers.Count; i++)
            {
                var c = settlers[i];
                if (c == null) continue;
                if (c.IsDefending) c.EndDefend();   // przelaczenie defend->hide: zdejmij AI obrony najpierw
                c.HideFromRaid();                    // housed -> Dom; bezdomny -> fallback (ucieczka, nie stoj w polu)
            }
        }
        State = CivState.Hiding;
    }

    /// <summary>DEFEND (DEF-05): WSZYSCY zywi cywile staja sie obroncami (niskie staty, BEZ rally).</summary>
    private void EnterDefending()
    {
        State = CivState.Defending;   // ustaw NAJPIERW — gdyby ktorys MakeDefender rzucil, stan i tak jest Defending

        var settlers = SettlerRegistry.Instance?.Settlers;
        int mobilized = 0, total = 0;
        if (settlers != null)
        {
            total = settlers.Count;
            for (int i = 0; i < settlers.Count; i++)
            {
                var c = settlers[i];
                if (c == null) continue;
                // Jesli byl schowany (DEF-06): MakeDefender przerywa hide-ruch (GoTo nadpisuje cel) i mobilizuje.
                // try/catch per cywil: wyjatek na jednym NIE moze zatrzymac mobilizacji reszty (bug "jeden walczy").
                try { c.MakeDefender(); mobilized++; }
                catch (System.Exception ex) { Debug.LogError($"CivRaid: MakeDefender wyjątek na {c.name}: {ex}"); }
            }
        }
        Debug.Log($"CivRaid: DEFEND — zmobilizowano {mobilized}/{total} cywili do walki (0 żywych wojowników).");
    }

    /// <summary>Koniec chowania (raid end): wszyscy schowani -&gt; do pracy (lub Dom jesli wolni).</summary>
    private void EndHideAll()
    {
        var settlers = SettlerRegistry.Instance?.Settlers;
        if (settlers != null)
        {
            for (int i = 0; i < settlers.Count; i++)
            {
                var c = settlers[i];
                if (c != null) c.EndHide();
            }
        }
        State = CivState.Returning;
    }

    /// <summary>Koniec obrony (raid end): ocalali obroncy zdejmuja AI i wracaja na stanowiska. Polegli juz w 4.1.</summary>
    private void ReturnDefendersAll()
    {
        var settlers = SettlerRegistry.Instance?.Settlers;
        if (settlers != null)
        {
            for (int i = 0; i < settlers.Count; i++)
            {
                var c = settlers[i];
                if (c == null) continue;          // polegly cywil wyrejestrowal sie (OnDisable) — null-check
                if (c.IsDefending) c.EndDefend();
            }
        }
        State = CivState.Returning;
    }
}
