using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Panel przypisywania pracowników / rekrutacji (Phase 4, D-05 / UI-06).
///
/// Subskrybuje BuildingSelector.OnBuildingSelected/OnSelectionCleared i wiąże WorkerSlots
/// wybranego budynku z UI:
///   - budynek produkcyjny (role == Worker): „Pracownicy: a/max" + przyciski + / − (AssignOne/UnassignOne),
///   - Koszary (role == Warrior): „Wojownicy: a/max" + przycisk „Rekrutuj wojownika" + koszt.
///
/// Rekrutacja = AssignOne() z rolą Warrior (D-04): konsumuje 1 wolną populację (+ opcjonalny koszt
/// zasobów z BuildingData), zwiększa licznik wojowników, NIE spawnuje jednostki na grid (wyjście
/// wojowników to Phase 5). Przyciski disabled gdy akcja niemożliwa + polski log na zablokowanej akcji.
///
/// Wszystkie referencje to null-safe [SerializeField] — Canvas/panel/przyciski/etykiety autoruje
/// człowiek w Unity (patrz 04-MANUAL-CHECKLIST.md), a ten skrypt je tylko spina.
/// </summary>
public class BuildingPanelController : MonoBehaviour
{
    [Header("Panel root (ukrywany gdy nic nie wybrane)")]
    [SerializeField] private GameObject panelRoot;

    [Header("Etykiety")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI slotsText;

    [Header("Przyciski przypisywania (produkcja)")]
    [SerializeField] private Button assignButton;
    [SerializeField] private Button unassignButton;

    [Header("Rekrutacja (Koszary)")]
    [SerializeField] private Button recruitButton;
    [SerializeField] private TextMeshProUGUI recruitCostText;

    [Header("Flaga zbiorki (Koszary, 05-03)")]
    [Tooltip("Przycisk 'Flaga' — tylko dla Koszar; wchodzi w tryb stawiania flagi dla tych Koszar.")]
    [SerializeField] private Button flagButton;

    [Header("Trening (Koszary, Phase 12)")]
    [Tooltip("Przycisk 'Trenuj' — rozpoczyna trening podnoszacy poziom Koszar (placi chleb).")]
    [SerializeField] private Button trainButton;
    [Tooltip("Tekst kosztu/poziomu treningu (np. 'Koszt: 3 chleba' / 'Maks. poziom').")]
    [SerializeField] private TextMeshProUGUI trainCostText;
    [Tooltip("Pasek postepu treningu: Image typu Filled (fillAmount = progress01).")]
    [SerializeField] private Image trainProgressFill;

    private WorkerSlots currentSlots;
    private Building currentBuilding;
    private KoszaryTraining currentTraining;

    // Fix 1: cached 1x1 white sprite for the training fill bar. A Filled Image with no sprite
    // renders a solid quad and ignores fillAmount; assigning a sprite lets it actually animate.
    // Created ONCE (static) to avoid per-open allocation.
    private static Sprite whiteFillSprite;

    // Fix 2: kolory paska treningu (idle = zielony, trening = wyszarzony/desaturowany).
    private static readonly Color trainFillIdleColor = new Color(0.30f, 0.80f, 0.35f, 1f);
    private static readonly Color trainFillBusyColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    void OnEnable()
    {
        BuildingSelector.OnBuildingSelected += Show;
        BuildingSelector.OnSelectionCleared += Hide;
    }

    void OnDisable()
    {
        BuildingSelector.OnBuildingSelected -= Show;
        BuildingSelector.OnSelectionCleared -= Hide;
    }

    void Start()
    {
        // Domyślnie schowany dopóki nic nie wybrano.
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Show(Building b)
    {
        if (b == null) { Hide(); return; }

        WorkerSlots slots = b.GetComponent<WorkerSlots>();
        if (slots == null)
        {
            // Budynek bez slotów pracy (np. Dom/Cytadela) — nie pokazuj panelu.
            Hide();
            return;
        }

        // Odepnij poprzedni (jeśli przeskakujemy między budynkami).
        if (currentSlots != null)
            currentSlots.OnSlotsChanged -= Refresh;
        if (currentTraining != null)
            currentTraining.OnTrainingChanged -= Refresh;

        currentBuilding = b;
        currentSlots = slots;
        currentSlots.OnSlotsChanged += Refresh;

        // Phase 12: trening tylko dla Koszar (komponent dolaczony przez Building.Initialize gdy isBarracks).
        currentTraining = b.GetComponent<KoszaryTraining>();
        if (currentTraining != null)
            currentTraining.OnTrainingChanged += Refresh;

        // Fix 1: HARDEN pasek postepu raz, niezaleznie od okablowania sceny — bez sprite Filled Image
        // renderuje pelny quad i ignoruje fillAmount. Ustaw typ/metode + przypisz sprite gdy brak.
        HardenTrainProgressFill();

        if (panelRoot != null) panelRoot.SetActive(true);

        if (titleText != null)
            titleText.text = b.buildingName;

        WireButton(assignButton, OnAssignClicked);
        WireButton(unassignButton, OnUnassignClicked);
        WireButton(recruitButton, OnRecruitClicked);
        WireButton(flagButton, OnFlagClicked);
        WireButton(trainButton, OnTrainClicked);

        // Wiersz rekrutacji tylko dla Koszar (role == Warrior).
        bool isBarracks = currentSlots.role == WorkerRole.Warrior;
        if (recruitButton != null) recruitButton.gameObject.SetActive(isBarracks);
        if (recruitCostText != null) recruitCostText.gameObject.SetActive(isBarracks);
        // 05-03: przycisk "Flaga" tylko dla Koszar (wystawia flage zbiorki dla tych Koszar).
        if (flagButton != null) flagButton.gameObject.SetActive(isBarracks);
        // Phase 12: trening (przycisk + koszt + pasek) tylko dla Koszar.
        if (trainButton != null) trainButton.gameObject.SetActive(isBarracks);
        if (trainCostText != null) trainCostText.gameObject.SetActive(isBarracks);
        if (trainProgressFill != null) trainProgressFill.gameObject.SetActive(isBarracks);
        // Dla Koszar przyciski +/- (produkcyjne przypisanie) nie mają sensu — chowamy je.
        if (assignButton != null) assignButton.gameObject.SetActive(!isBarracks);
        if (unassignButton != null) unassignButton.gameObject.SetActive(!isBarracks);

        Refresh();
    }

    // Fix 1: upewnij sie, ze pasek postepu moze faktycznie renderowac wypelnienie.
    // Filled Image bez sprite rysuje pelny prostokat i ignoruje fillAmount; przypisujemy
    // wspoldzielony bialy sprite 1x1 (tworzony raz) i wymuszamy typ/metode.
    void HardenTrainProgressFill()
    {
        if (trainProgressFill == null) return;

        trainProgressFill.type = Image.Type.Filled;
        trainProgressFill.fillMethod = Image.FillMethod.Horizontal;

        if (trainProgressFill.sprite == null)
        {
            if (whiteFillSprite == null)
            {
                whiteFillSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f));
            }
            trainProgressFill.sprite = whiteFillSprite;
        }
    }

    // Fix 2: panel odswieza sie na zywo (postep paska + kolor + stan przyciskow), nie tylko
    // przy otwarciu. Early-return gdy panel zamkniety (currentSlots == null).
    void Update()
    {
        if (currentSlots == null) return;

        if (trainProgressFill != null)
        {
            // (a) prowadz wypelnienie co klatke.
            trainProgressFill.fillAmount = currentTraining != null ? currentTraining.progress01 : 0f;

            // (b) kolor: zielony gdy bezczynny, wyszarzony gdy trening trwa (wyszarza sie i wypelnia).
            bool busy = currentTraining != null && currentTraining.IsTraining;
            trainProgressFill.color = busy ? trainFillBusyColor : trainFillIdleColor;
        }

        // (c) odswiez na zywo stan przyciskow/koszt (Refresh tylko ustawia interactable/teksty/fill,
        // NIE dodaje listenerow onClick — bezpieczne co klatke; sam guarduje currentSlots == null).
        Refresh();
    }

    void Hide()
    {
        if (currentSlots != null)
            currentSlots.OnSlotsChanged -= Refresh;
        if (currentTraining != null)
            currentTraining.OnTrainingChanged -= Refresh;
        currentSlots = null;
        currentBuilding = null;
        currentTraining = null;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Refresh()
    {
        if (currentSlots == null) return;

        bool isBarracks = currentSlots.role == WorkerRole.Warrior;

        if (slotsText != null)
        {
            string label = isBarracks ? "Wojownicy" : "Pracownicy";
            slotsText.text = $"{label}: {currentSlots.assignedWorkers}/{currentSlots.maxWorkers}";
        }

        if (assignButton != null)
            assignButton.interactable = currentSlots.CanAssign;
        if (unassignButton != null)
            unassignButton.interactable = currentSlots.CanUnassign;

        if (isBarracks)
        {
            if (recruitButton != null)
                recruitButton.interactable = currentSlots.CanAssign && CanAffordRecruit();
            if (recruitCostText != null)
                recruitCostText.text = RecruitCostLabel();

            // Phase 12: stan treningu — przycisk disabled gdy brak chleba / max poziom / trening trwa.
            if (trainButton != null)
                trainButton.interactable = currentTraining != null && currentTraining.CanTrain;

            if (trainCostText != null)
            {
                if (currentTraining == null)
                    trainCostText.text = string.Empty;
                else if (!currentSlots.CanLevelUp)
                    trainCostText.text = "Maks. poziom";
                else if (currentTraining.IsTraining)
                    trainCostText.text = $"Trening... (poziom {currentSlots.Level}/{currentSlots.MaxLevel})";
                else
                    trainCostText.text = $"Koszt: {currentTraining.NextTrainCost()} chleba";
            }

            if (trainProgressFill != null)
                trainProgressFill.fillAmount = currentTraining != null ? currentTraining.progress01 : 0f;
        }
    }

    // === Akcje przycisków ===

    void OnAssignClicked()
    {
        if (currentSlots == null) return;
        currentSlots.AssignOne();   // sam loguje po polsku gdy się nie da
        Refresh();
    }

    void OnUnassignClicked()
    {
        if (currentSlots == null) return;
        currentSlots.UnassignOne();
        Refresh();
    }

    // Koszary (UI-06 / D-04): rekrutacja = zapłać koszt + AssignOne(Warrior), bez spawnu jednostki.
    void OnRecruitClicked()
    {
        if (currentSlots == null) return;

        if (!CanAffordRecruit())
        {
            Debug.Log("Brak zasobów na rekrutację");
            Refresh();
            return;
        }

        if (!currentSlots.CanAssign)
        {
            // AssignOne i tak zaloguje, ale złap też brak wolnej populacji/slotów wprost.
            Debug.Log("Brak wolnej populacji lub brak slotów");
            Refresh();
            return;
        }

        PayRecruit();
        if (currentSlots.AssignOne())   // GARNIZON: od razu wystawia fizycznego wojownika przy Koszarach
        {
            Debug.Log($"Zrekrutowano wojownika (Wojownicy: {currentSlots.assignedWorkers})");
            // Garnizon (nowy model): AssignOne juz wystawil wojownika (takze w trakcie raidu) — bez DeployOneFrom.
        }

        Refresh();
    }

    // 05-03 (D-02a): wejdz w tryb stawiania flagi zbiorki dla wybranych Koszar.
    void OnFlagClicked()
    {
        if (currentBuilding == null) return;
        if (FlagPlacement.Instance == null)
        {
            Debug.LogWarning("[BuildingPanel] Brak FlagPlacement na scenie — nie mogę wystawić flagi.");
            return;
        }
        FlagPlacement.Instance.BeginPlacement(currentBuilding);
    }

    // Phase 12 (TRAIN-01): rozpocznij trening Koszar. BeginTraining sam loguje po polsku gdy sie nie da.
    void OnTrainClicked()
    {
        if (currentTraining == null)
        {
            Debug.Log("Ten budynek nie może trenować");
            return;
        }
        currentTraining.BeginTraining();
        Refresh();
    }

    // === Koszt rekrutacji (z BuildingData wybranych Koszar) ===

    int RecruitWood() => currentBuilding != null && currentBuilding.buildingData != null
        ? currentBuilding.buildingData.recruitWoodCost : 0;

    int RecruitStone() => currentBuilding != null && currentBuilding.buildingData != null
        ? currentBuilding.buildingData.recruitStoneCost : 0;

    bool CanAffordRecruit()
    {
        if (ResourceManager.Instance == null) return false;
        bool hasWood = ResourceManager.Instance.GetResourceAmount("drewno") >= RecruitWood();
        bool hasStone = ResourceManager.Instance.GetResourceAmount("kamien") >= RecruitStone();
        return hasWood && hasStone;
    }

    void PayRecruit()
    {
        if (ResourceManager.Instance == null) return;
        if (RecruitWood() > 0) ResourceManager.Instance.RemoveResource("drewno", RecruitWood());
        if (RecruitStone() > 0) ResourceManager.Instance.RemoveResource("kamien", RecruitStone());
    }

    string RecruitCostLabel()
    {
        int wood = RecruitWood();
        int stone = RecruitStone();
        if (wood == 0 && stone == 0)
            return "Koszt: 1 osadnik";
        return $"Koszt: 1 osadnik, {wood} drewna, {stone} kamienia";
    }

    static void WireButton(Button button, UnityEngine.Events.UnityAction handler)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(handler);
    }
}
