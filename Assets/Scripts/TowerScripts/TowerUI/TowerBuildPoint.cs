using UnityEngine;

public sealed class TowerBuildPoint : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float constructionDuration = 1.5f;
    [SerializeField] private GameObject constructionVisual;
    [SerializeField] private SpriteRenderer progressFill;
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private GameObject magicPrefab;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject guardPrefab;
    [SerializeField] private Transform buildPoint;
    [SerializeField] private Sprite towerActionButtonSprite;
    [SerializeField] private Sprite towerActionRingSprite;
    [SerializeField] private Sprite rallyActionIcon;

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

        Transform anchor = buildPoint != null ? buildPoint : transform;
        currentTower = Instantiate(pendingTowerPrefab, anchor.position, anchor.rotation);
        var attack = currentTower.GetComponent<AttackTower>();
        var guard = currentTower.GetComponent<GuardTower>();
        if (attack != null || guard != null)
            currentTower.AddComponent<TowerActionMenu>().Initialize(
                towerActionButtonSprite, towerActionRingSprite, rallyActionIcon, attack, guard);
        pendingTowerPrefab = null;
        constructionVisual.SetActive(false);
    }

    private void OnDestroy()
    {
        if (currentTower != null)
            Destroy(currentTower);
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

        GameManager manager = GameManager.FindForScene(gameObject.scene);
        if (manager != null && !manager.TryPurchaseTower(selectedPrefab))
            return false;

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
