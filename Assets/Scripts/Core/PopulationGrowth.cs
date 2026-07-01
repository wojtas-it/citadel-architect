using UnityEngine;

/// <summary>
/// Przyrost populacji: nowi osadnicy przychodza z czasem, jesli jest WOLNE MIEJSCE w Domu (HousingFree > 0).
/// Tempo "szybko": 1 osadnik na ZMIANE pory dnia (swit/zmierzch) = ~1 na pol dnia.
///
/// Dzieki temu: puste Domy sie zapelniaja, po stratach w najezdzie osada sie odbudowuje, a gdy zrobisz
/// z cywili wojownikow (zwalniaja miejsce w Domu), nowi cywile naplywaja na ich miejsce. Limit cywili =
/// laczna pojemnosc Domow (rosniemy tylko gdy HousingFree > 0); limit wojska = sloty Koszar.
///
/// Implementacja: AddMaxPopulation(1) -> SettlerRegistry sam zespawnuje fizycznego cywila, ktory zajmie
/// wolny slot mieszkalny. Wstrzymane w czasie najazdu i podczas stawiania Cytadeli. Self-bootstrap.
/// </summary>
public class PopulationGrowth : MonoBehaviour
{
    static PopulationGrowth instance;
    private DayNightCycle subscribedDnc;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("PopulationGrowth");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PopulationGrowth>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    void OnDestroy()
    {
        if (subscribedDnc != null) subscribedDnc.OnPhaseChanged -= HandlePhaseChanged;
        if (instance == this) instance = null;
    }

    void Update()
    {
        // Subskrybuj BIEZACY DayNightCycle (jest tworzony na nowo per scena rozgrywki).
        var dnc = DayNightCycle.Instance;
        if (dnc != subscribedDnc)
        {
            if (subscribedDnc != null) subscribedDnc.OnPhaseChanged -= HandlePhaseChanged;
            subscribedDnc = dnc;
            if (dnc != null) dnc.OnPhaseChanged += HandlePhaseChanged;
        }
    }

    // Swit lub zmierzch (~co pol dnia) -> sprobuj dodac jednego osadnika.
    void HandlePhaseChanged(DayNightCycle.Phase phase)
    {
        var pm = PopulationManager.Instance;
        if (pm == null) return;

        // Nie rosnij zanim postawisz Cytadele, ani w trakcie najazdu (oblezona osada nie przyjmuje przybyszow).
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameManager.GameState.PlacingCitadel) return;
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>()) return;

        // Niezadowolona osada NIE przyciaga nowych osadnikow (bramka morale -> domyka spirale).
        if (pm.morale < 40f) return;

        // Bez warstwy osadnikow nie ma kto zajac wolnego miejsca w Domu -> HousingFree nigdy nie spadnie
        // i przyrost rosnie w nieskonczonosc. Wymagamy SettlerRegistry (jest w GameScene).
        if (SettlerRegistry.Instance == null) return;

        if (!HasFreeHousing()) return;   // brak wolnych miejsc w Domach -> brak przyrostu

        pm.AddMaxPopulation(1);
        Debug.Log("PopulationGrowth: przybył nowy osadnik (wolne miejsce w Domu).");
    }

    static bool HasFreeHousing()
    {
        Building[] all = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
            if (all[i] != null && all[i].HousingFree > 0) return true;
        return false;
    }
}
