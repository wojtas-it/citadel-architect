using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// HUD pory dnia (Phase 10, DAYNIGHT-03). Czyta DayNightCycle.Instance w Update i pisze countdown.
/// SEPARATE component — HUDController.cs jest Windows-1250 (D-02).
///
/// FIX (2026-05-30): pole `countdownText` PRZYWRÓCONE (wcześniejszy rewrite zmienił nazwę → rozłączył
/// podpięcie w scenie, timer przestał się pokazywać). Tekst countdownu używa SŁÓW „Dzień"/„Noc"
/// zamiast glifów ☀/☾ (LiberationSans ich nie ma → spam „character not found"). Glify zostają tylko
/// jako OPCJONALNE pole iconText (domyślnie puste).
/// </summary>
public class DayNightDisplay : MonoBehaviour
{
    [Header("Countdown (DAYNIGHT-03) — GŁÓWNE pole HUD")]
    [Tooltip("Tekst countdownu, np. „Dzień 47s\". Podepnij TMP tutaj.")]
    [SerializeField] private TextMeshProUGUI countdownText;

    [Tooltip("Słowo dla dnia.")]
    [SerializeField] private string dayWord = "Dzień";
    [Tooltip("Słowo dla nocy.")]
    [SerializeField] private string nightWord = "Noc";

    [Tooltip("Pokaż numer dnia w countdownie (np. „Dzień 47s (Dzień 2)\").")]
    [SerializeField] private bool showDayNumberInline = true;

    [Header("Opcjonalny osobny licznik dni (TMP)")]
    [SerializeField] private TextMeshProUGUI dayNumberText;

    [Header("Opcjonalna ikona (Image sprite-swap)")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Sprite sunSprite;
    [SerializeField] private Sprite moonSprite;

    [Header("Opcjonalny glif ikony (TMP) — domyślnie pusty, by uniknąć braku znaku w foncie")]
    [SerializeField] private TextMeshProUGUI iconText;
    [Tooltip("Glif dnia (np. ☀). Zostaw pusty jeśli font nie ma znaku.")]
    [SerializeField] private string sunGlyph = "";
    [Tooltip("Glif nocy (np. ☾). Zostaw pusty jeśli font nie ma znaku.")]
    [SerializeField] private string moonGlyph = "";

    private DayNightCycle.Phase lastPhase;
    private bool hasLastPhase = false;

    void Update()
    {
        DayNightCycle cycle = DayNightCycle.Instance;
        if (cycle == null) return;

        bool isNight = cycle.IsNight;
        int secondsLeft = Mathf.CeilToInt(cycle.TimeRemainingInPhase);
        string word = isNight ? nightWord : dayWord;

        // Countdown — TYLKO odliczanie sekund do końca dnia/nocy (numer dnia jest w ObjectiveBar).
        if (countdownText != null)
            countdownText.text = $"{word} {secondsLeft}s";

        // Stary "Dzień X" pod timerem ZASTĄPIONY przez "Pora roku" (numer dnia jest w ObjectiveBar).
        if (dayNumberText != null)
        {
            var sm = SeasonManager.Instance;
            dayNumberText.text = sm != null ? $"Pora roku: {SeasonNamePl(sm.CurrentSeason)}" : "Pora roku: -";
            dayNumberText.color = (sm != null && sm.IsWinter)
                ? new Color(0.65f, 0.85f, 1f, 1f)       // jasnoniebieski zimą
                : new Color(0.90f, 0.86f, 0.72f, 1f);   // pergamin
        }

        if (!hasLastPhase || cycle.CurrentPhase != lastPhase)
        {
            lastPhase = cycle.CurrentPhase;
            hasLastPhase = true;
            RefreshIcon(isNight);
        }
    }

    private static string SeasonNamePl(SeasonManager.Season s)
    {
        switch (s)
        {
            case SeasonManager.Season.Wiosna: return "Wiosna";
            case SeasonManager.Season.Lato:   return "Lato";
            case SeasonManager.Season.Jesien: return "Jesień";
            case SeasonManager.Season.Zima:   return "Zima";
            default: return "-";
        }
    }

    private void RefreshIcon(bool isNight)
    {
        if (iconImage != null)
        {
            Sprite target = isNight ? moonSprite : sunSprite;
            if (target != null) iconImage.sprite = target;
        }
        // Glif tylko jeśli ustawiony (domyślnie pusty → nic nie pisze, brak warninga).
        if (iconText != null)
        {
            string glyph = isNight ? moonGlyph : sunGlyph;
            if (!string.IsNullOrEmpty(glyph)) iconText.text = glyph;
        }
    }
}
