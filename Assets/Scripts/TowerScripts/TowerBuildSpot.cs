
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class TowerBuildSpot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("건설 지점 표시")]
    [SerializeField] private Sprite hoverSprite;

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
    private Image spotImage;
    private Sprite idleSprite;

    private void Awake()
    {
        spotImage = GetComponent<Image>();
        idleSprite = spotImage.sprite;
    }

    private void OnDisable()
    {
        bool wasBuilding = pendingTowerPrefab != null;
        pendingTowerPrefab = null;
        spotImage.sprite = idleSprite;

        if (wasBuilding)
        {
            SetConstructionVisible(false);
            spotImage.enabled = true;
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

    private void LateUpdate()
    {
        if (currentTower == null && pendingTowerPrefab == null && !spotImage.enabled)
        {
            spotImage.enabled = true;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isActiveAndEnabled && currentTower == null &&
            pendingTowerPrefab == null && hoverSprite != null)
        {
            spotImage.sprite = hoverSprite;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        spotImage.sprite = idleSprite;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isActiveAndEnabled && eventData.button == PointerEventData.InputButton.Left)
        {
            BuildTower(TowerType.Arrow);
        }
    }

    public void BuildTower(TowerType towerType)
    {
        if (!Application.isPlaying || !isActiveAndEnabled ||
            currentTower != null || pendingTowerPrefab != null)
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
        spotImage.sprite = idleSprite;
        spotImage.enabled = false;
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

    // 이번 단계에서 화살 타워만 테스트
    [ContextMenu("Test Build Arrow")]
    private void TestBuildArrow()
    {
        BuildTower(TowerType.Arrow);
    }
}
