using UnityEngine;

public sealed class WaveStartButton : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UnityEngine.UI.Button button;
    [SerializeField] private UnityEngine.UI.Image ringImage;

    private void OnEnable() => button.onClick.AddListener(gameManager.StartNextWave);

    private void OnDisable() => button.onClick.RemoveListener(gameManager.StartNextWave);

    private void LateUpdate()
    {
        bool available = gameManager.CanStartWave;
        if (button.gameObject.activeSelf != available)
            button.gameObject.SetActive(available);

        if (ringImage == null) return;

        ringImage.enabled = available;
        if (!available) return;

        ringImage.fillAmount = gameManager.CurrentWave == 0
            ? 1f
            : Mathf.Clamp01(1f - gameManager.SecondsUntilNextWave / gameManager.EarlyStartWindow);
    }
}
