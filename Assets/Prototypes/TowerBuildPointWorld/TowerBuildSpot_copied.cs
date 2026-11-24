using UnityEngine;

public sealed class TowerBuildSpot_copied : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float constructionDuration = 1.5f;
    [SerializeField] private GameObject constructionVisual;
    [SerializeField] private SpriteRenderer progressFill;
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private GameObject magicPrefab;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject guardPrefab;
    [SerializeField] private Transform buildPoint;

    private GameObject currentTower;
    private GameObject pendingTowerPrefab;
    private float constructionElapsed;
    private float progressLeft;
    private Vector3 progressScale;

    public bool CanBuild => isActiveAndEnabled && currentTower == null && pendingTowerPrefab == null;

    private void Awake()
    {
        progressScale = progressFill.transform.localScale;
        progressLeft = progressFill.transform.localPosition.x - progressFill.sprite.bounds.extents.x * progressScale.x;
        constructionVisual.SetActive(false);
    }

    private void OnDisable()
    {
        pendingTowerPrefab = null;
        constructionVisual.SetActive(false);
    }

    private void Update()
    {
        if (pendingTowerPrefab == null) return;

        constructionElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(constructionElapsed / constructionDuration);
        SetProgress(progress);
        if (progress < 1f) return;

        currentTower = Instantiate(pendingTowerPrefab, buildPoint, false);
        currentTower.transform.localPosition = Vector3.zero;
        currentTower.SetActive(true);
        pendingTowerPrefab = null;
        constructionVisual.SetActive(false);
    }

    public bool BuildTower(TowerType towerType)
    {
        if (!Application.isPlaying || !CanBuild) return false;

        GameObject selectedPrefab = towerType switch
        {
            TowerType.Arrow => arrowPrefab,
            TowerType.Magic => magicPrefab,
            TowerType.Bomb => bombPrefab,
            TowerType.Guard => guardPrefab,
            _ => null,
        };
        if (selectedPrefab == null) return false;

        pendingTowerPrefab = selectedPrefab;
        constructionElapsed = 0f;
        SetProgress(0f);
        constructionVisual.SetActive(true);
        return true;
    }

    private void SetProgress(float progress)
    {
        Transform fill = progressFill.transform;
        Vector3 scale = progressScale;
        scale.x *= progress;
        fill.localScale = scale;

        Vector3 position = fill.localPosition;
        position.x = progressLeft + progressFill.sprite.bounds.extents.x * scale.x;
        fill.localPosition = position;
    }
}
