using UnityEngine;

public sealed class TowerBuildPoint : MonoBehaviour
{
    private const float TowerDepthPerWorldY = 0.01f;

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

        Transform anchor = buildPoint != null ? buildPoint : transform;
        currentTower = Instantiate(pendingTowerPrefab, anchor.position, anchor.rotation);

        Transform towerSprite = currentTower.transform.Find("Sprite");
        if (towerSprite != null)
        {
            Vector3 position = towerSprite.position;
            position.z += anchor.position.y * TowerDepthPerWorldY;
            towerSprite.position = position;
        }

        pendingTowerPrefab = null;
        constructionVisual.SetActive(false);
    }

    private void OnDestroy()
    {
        if (currentTower != null)
            Destroy(currentTower);
    }

    internal TowerData GetTowerData(TowerType towerType)
    {
        GameObject prefab = GetTowerPrefab(towerType);
        return prefab != null ? prefab.GetComponent<ITowerDataProvider>()?.Data : null;
    }

    private GameObject GetTowerPrefab(TowerType towerType) => towerType switch
        {
            TowerType.Arrow => arrowPrefab,
            TowerType.Magic => magicPrefab,
            TowerType.Bomb => bombPrefab,
            TowerType.Guard => guardPrefab,
            _ => null,
        };

    public bool BuildTower(TowerType towerType)
    {
        if (!Application.isPlaying || !CanBuild) return false;

        GameObject selectedPrefab = GetTowerPrefab(towerType);
        if (selectedPrefab == null) return false;

        GameManager manager = GameManager.FindForScene(gameObject.scene);
        if (manager == null || !manager.TryPurchaseTower(selectedPrefab))
            return false;

        pendingTowerPrefab = selectedPrefab;
        constructionElapsed = 0f;
        SetProgress(0f);
        constructionVisual.SetActive(true);
        Transform anchor = buildPoint != null ? buildPoint : transform;
        GameAudio.PlayBattle(BattleSound.TowerBuildStart, anchor.position);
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
