using UnityEngine;

// 건설 지점의 타워 생성과 건설 진행만 담당한다.
// 버튼 이미지 전환과 클릭은 BuildPointUI + Unity Button에서 처리한다.
public class TowerBuildSpot : MonoBehaviour
{
    [Header("건설 진행")]
    [SerializeField, Min(0.01f)] private float constructionDuration = 1.5f;
    [SerializeField] private GameObject constructionVisual;
    [SerializeField] private RectTransform progressFill;

    [Header("타워 프리팹")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private GameObject magicPrefab;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject guardPrefab;

    [Header("건설 위치")]
    [SerializeField] private Transform buildPoint;

    private GameObject currentTower;
    private GameObject pendingTowerPrefab;
    private float constructionElapsed;

    // BuildPointUI에서 버튼 표시 및 클릭 가능 여부를 결정할 때 사용한다.
    public bool CanBuild => isActiveAndEnabled &&
                            currentTower == null &&
                            pendingTowerPrefab == null;

    private void OnDisable()
    {
        bool wasBuilding = pendingTowerPrefab != null;
        pendingTowerPrefab = null;

        if (wasBuilding)
        {
            SetConstructionVisible(false);
        }
    }

    private void Update()
    {
        if (pendingTowerPrefab == null)
        {
            return;
        }

        constructionElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(constructionElapsed / constructionDuration);
        SetProgress(progress);

        if (progress < 1f)
        {
            return;
        }

        Transform parent = buildPoint != null ? buildPoint : transform;
        currentTower = Instantiate(pendingTowerPrefab, parent, false);
        currentTower.transform.localPosition = Vector3.zero;
        pendingTowerPrefab = null;
        SetConstructionVisible(false);
    }

    public void BuildTower(TowerType towerType)
    {
        if (!Application.isPlaying || !CanBuild)
        {
            return;
        }

        GameObject selectedPrefab = towerType switch
        {
            TowerType.Arrow => arrowPrefab,
            TowerType.Magic => magicPrefab,
            TowerType.Bomb => bombPrefab,
            TowerType.Barracks => guardPrefab,
            _ => null
        };

        if (selectedPrefab == null)
        {
            Debug.LogWarning("선택한 타워의 프리팹이 없습니다.", this);
            return;
        }

        pendingTowerPrefab = selectedPrefab;
        constructionElapsed = 0f;
        SetProgress(0f);
        SetConstructionVisible(true);
    }

    private void SetProgress(float progress)
    {
        if (progressFill != null)
        {
            Vector2 max = progressFill.anchorMax;
            max.x = Mathf.Lerp(progressFill.anchorMin.x, 0.975f, progress);
            progressFill.anchorMax = max;
        }
    }

    private void SetConstructionVisible(bool visible)
    {
        if (constructionVisual != null)
        {
            constructionVisual.SetActive(visible);
        }
    }

    // 기존 테스트 메뉴 유지
    [ContextMenu("Test Build Arrow")]
    private void TestBuildArrow()
    {
        BuildTower(TowerType.Arrow);
    }
}
