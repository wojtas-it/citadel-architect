using UnityEngine;
using TMPro;

public class ClockDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI clockText;

    void Update()
    {
        if (GameClock.Instance != null)
        {
            clockText.text = GameClock.Instance.GetFormattedTime();
        }
    }
}