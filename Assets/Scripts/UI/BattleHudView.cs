using TMPro;
using UnityEngine;

public sealed class BattleHudView : MonoBehaviour
{
    private const float GoldFlashDuration = 0.45f;

    [SerializeField] private TMP_Text waveLabel;
    [SerializeField] private TMP_Text livesLabel;
    [SerializeField] private TMP_Text goldLabel;
    [SerializeField] private Transform victoryWindow;
    [SerializeField] private Transform defeatWindow;

    private Color goldColor;
    private float goldFlashEnd;

    private void Awake() => goldColor = goldLabel.color;

    private void Update()
    {
        if (goldFlashEnd > 0f && Time.unscaledTime >= goldFlashEnd)
        {
            goldLabel.color = goldColor;
            goldFlashEnd = 0f;
        }
    }

    internal void SetWaveText(string text) => waveLabel.text = text;

    internal void SetLives(int lives) => livesLabel.SetText("{0}", lives);

    internal void SetGold(int balance, int delta)
    {
        goldLabel.text = balance.ToString();
        if (delta == 0) return;

        goldLabel.color = delta > 0 ? new Color(0.65f, 1f, 0.47f) : new Color(1f, 0.68f, 0.42f);
        goldFlashEnd = Time.unscaledTime + GoldFlashDuration;
    }

    internal void SetResult(bool showVictory, bool showDefeat)
    {
        if (victoryWindow != null) victoryWindow.gameObject.SetActive(showVictory);
        if (defeatWindow != null) defeatWindow.gameObject.SetActive(showDefeat);
    }
}
