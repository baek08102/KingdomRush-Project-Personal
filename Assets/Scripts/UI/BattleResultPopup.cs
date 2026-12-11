using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public sealed class BattleResultPopup : MonoBehaviour
{
    private const float EntranceDuration = 0.25f;
    private const float StartScale = 0.9f;

    private CanvasGroup canvasGroup;
    private Vector3 shownScale;
    private float shownAlpha;
    private bool shownInteractable;
    private float startedAt;
    private bool animating;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        shownScale = transform.localScale;
        shownAlpha = canvasGroup.alpha;
        shownInteractable = canvasGroup.interactable;
    }

    private void OnEnable()
    {
        startedAt = Time.unscaledTime;
        animating = true;
        canvasGroup.interactable = false;
        ApplyProgress(0f);
    }

    private void Update()
    {
        if (!animating)
            return;

        float progress = Mathf.Clamp01((Time.unscaledTime - startedAt) / EntranceDuration);
        ApplyProgress(progress);
        if (progress >= 1f)
            FinishEntrance();
    }

    private void OnDisable() => FinishEntrance();

    private void ApplyProgress(float progress)
    {
        float remaining = 1f - progress;
        float eased = 1f - remaining * remaining * remaining;
        transform.localScale = shownScale * Mathf.Lerp(StartScale, 1f, eased);
        canvasGroup.alpha = shownAlpha * eased;
    }

    private void FinishEntrance()
    {
        animating = false;
        transform.localScale = shownScale;
        canvasGroup.alpha = shownAlpha;
        canvasGroup.interactable = shownInteractable;
    }
}
