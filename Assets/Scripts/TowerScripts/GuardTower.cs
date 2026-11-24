using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// GuardTower 프리팹에 붙이는 병사 소환 및 충원 컴포넌트.
// 병사 3명(기본 설정)을 생성하고, 쓰러진 병사를 설정 시간 뒤 충원한다.
public class GuardTower : MonoBehaviour
{
    [Header("병영 데이터")]
    [SerializeField] private GuardsSoldierData soldierData;

    [Header("프리팹 및 집결 위치")]
    [SerializeField] private GuardSoldier soldierPrefab;
    [SerializeField] private RectTransform rallyPoint;
    [SerializeField] private Button towerButton;
    [SerializeField] private GameObject towerRing;
    [SerializeField] private Button rallyButton;
    [SerializeField] private Sprite invalidRallySprite;

    [Header("병사 이동 범위")]
    [SerializeField, Min(1f)] private float movementRadius = 300f;
    [SerializeField, Min(0f)] private float formationRadius = 32f;

    [Header("몬스터 탐색")]
    [SerializeField] private string monsterTag = "Monster";
    [SerializeField] private bool showDebugLog = true;

    private RectTransform soldierParent;
    private GuardSoldier[] soldiers;
    private Coroutine[] respawnCoroutines;
    private bool initialized;
    private bool shuttingDown;
    private int rallyPlacementFrame = -1;
    private Camera canvasCamera;
    private RectTransform rallyOverlay;
    private RectTransform rangeIndicator;
    private RectTransform invalidIndicator;
    private float invalidIndicatorUntil;

    private float MovementRadius => Mathf.Max(1f, movementRadius);
    private float FormationRadius => Mathf.Clamp(formationRadius, 0f, MovementRadius);
    public Vector2 Center => soldierParent.InverseTransformPoint(transform.position);
    public Vector2 RallyPosition => soldierParent.InverseTransformPoint(rallyPoint.position);

    public bool IsInMovementRange(Vector2 position)
    {
        return (position - Center).sqrMagnitude <= MovementRadius * MovementRadius;
    }

    public Vector2 ClampToMovementRange(Vector2 position)
    {
        Vector2 center = Center;
        return center + Vector2.ClampMagnitude(position - center, MovementRadius);
    }

    public Vector2 GetFormationPosition(Vector2 offset)
    {
        Vector2 center = Center;
        Vector2 groupCenter = center +
            Vector2.ClampMagnitude(RallyPosition - center, MovementRadius - FormationRadius);
        return groupCenter + offset;
    }

    private void Start()
    {
        if (soldierData == null || soldierPrefab == null || rallyPoint == null)
        {
            Debug.LogError("[GuardTower] Soldier Data / Soldier Prefab / Rally Point를 연결하세요.", this);
            enabled = false;
            return;
        }

        // 프리팹 에셋에는 씬의 Canvas를 직접 연결할 수 없으므로 실행 시 자동 탐색한다.
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || !(canvas.rootCanvas.transform is RectTransform))
        {
            Debug.LogError("[GuardTower] UI 병영을 Canvas 아래에 배치해야 합니다.", this);
            enabled = false;
            return;
        }

        soldierParent = (RectTransform)canvas.rootCanvas.transform;
        canvasCamera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.rootCanvas.worldCamera;
        if (towerButton != null) towerButton.onClick.AddListener(ToggleTowerRing);
        if (rallyButton != null) rallyButton.onClick.AddListener(BeginRallyPlacement);

        int count = Mathf.Max(1, soldierData.soldierCount);
        soldiers = new GuardSoldier[count];
        respawnCoroutines = new Coroutine[count];
        initialized = true;
        SetRallyPosition(ClampToMovementRange(RallyPosition));

        for (int i = 0; i < count; i++)
            SpawnSoldier(i);
    }

    private void ToggleTowerRing()
    {
        if (!isActiveAndEnabled) return;
        EndRallyPlacement();
        if (towerRing != null)
            towerRing.SetActive(!towerRing.activeSelf);
    }

    private void BeginRallyPlacement()
    {
        if (!isActiveAndEnabled || !initialized) return;
        rallyPlacementFrame = Time.frameCount;
        if (towerRing != null)
            towerRing.SetActive(false);
        if (rallyOverlay == null)
            CreateRallyOverlay();
        rallyOverlay.SetAsLastSibling();
        if (invalidIndicator != null)
            invalidIndicator.gameObject.SetActive(false);
        RefreshRangeIndicator();
        rallyOverlay.gameObject.SetActive(true);
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (rallyPlacementFrame < 0)
            return;

        RefreshRangeIndicator();
        if (invalidIndicator != null && invalidIndicator.gameObject.activeSelf &&
            Time.unscaledTime >= invalidIndicatorUntil)
            invalidIndicator.gameObject.SetActive(false);

        if (rallyPlacementFrame == Time.frameCount || mouse == null)
            return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            EndRallyPlacement();
            return;
        }

        if (!mouse.leftButton.wasReleasedThisFrame)
            return;

        Vector2 screenPosition = mouse.position.ReadValue();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                soldierParent, screenPosition, canvasCamera, out Vector2 localPoint))
            return;

        if (!soldierParent.rect.Contains(localPoint) || !IsInMovementRange(localPoint))
        {
            if (invalidIndicator != null)
            {
                invalidIndicator.anchoredPosition = localPoint;
                invalidIndicatorUntil = Time.unscaledTime + 0.65f;
                invalidIndicator.gameObject.SetActive(true);
            }
            return;
        }

        SetRallyPosition(localPoint);
        EndRallyPlacement();
    }

    private void SetRallyPosition(Vector2 localPoint)
    {
        Vector3 canvasPosition = soldierParent.InverseTransformPoint(rallyPoint.position);
        rallyPoint.position = soldierParent.TransformPoint(new Vector3(localPoint.x, localPoint.y, canvasPosition.z));
    }

    private void EndRallyPlacement()
    {
        rallyPlacementFrame = -1;
        if (rallyOverlay != null)
            rallyOverlay.gameObject.SetActive(false);
    }

    private void RefreshRangeIndicator()
    {
        rangeIndicator.anchoredPosition = Center;
        rangeIndicator.sizeDelta = Vector2.one * (2f * MovementRadius);
    }

    private void CreateRallyOverlay()
    {
        var overlay = new GameObject("Rally Placement", typeof(RectTransform), typeof(Canvas),
            typeof(GraphicRaycaster), typeof(Image));
        overlay.layer = gameObject.layer;
        rallyOverlay = (RectTransform)overlay.transform;
        rallyOverlay.SetParent(soldierParent, false);
        rallyOverlay.anchorMin = Vector2.zero;
        rallyOverlay.anchorMax = Vector2.one;
        rallyOverlay.pivot = soldierParent.pivot;
        rallyOverlay.offsetMin = Vector2.zero;
        rallyOverlay.offsetMax = Vector2.zero;
        var overlayCanvas = overlay.GetComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 1000;
        var blocker = overlay.GetComponent<Image>();
        blocker.color = Color.clear;
        blocker.canvasRenderer.cullTransparentMesh = false;

        var range = CreateIndicator<GuardRallyGraphic>("Movement Range");
        range.color = new Color(0.23f, 0.62f, 0.84f, 0.4f);
        rangeIndicator = range.rectTransform;

        if (invalidRallySprite != null)
        {
            var marker = CreateIndicator<Image>("Invalid Rally Point");
            marker.sprite = invalidRallySprite;
            invalidIndicator = marker.rectTransform;
            invalidIndicator.sizeDelta = new Vector2(42f, 42f);
        }
    }

    private T CreateIndicator<T>(string label) where T : Graphic
    {
        var visual = new GameObject(label, typeof(RectTransform), typeof(T));
        visual.layer = rallyOverlay.gameObject.layer;
        var graphic = visual.GetComponent<T>();
        graphic.transform.SetParent(rallyOverlay, false);
        graphic.rectTransform.anchorMin = rallyOverlay.pivot;
        graphic.rectTransform.anchorMax = rallyOverlay.pivot;
        graphic.raycastTarget = false;
        return graphic;
    }

    private void SpawnSoldier(int index)
    {
        GuardSoldier soldier = Instantiate(soldierPrefab, soldierParent, false);
        soldier.name = $"GuardSoldier_{index + 1}";
        soldiers[index] = soldier;
        soldier.Died += OnSoldierDied;
        float angle = Mathf.PI * 0.5f - 2f * Mathf.PI * index / soldiers.Length;
        Vector2 offset = soldiers.Length == 1 ? Vector2.zero :
            new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * FormationRadius;
        soldier.Initialize(
            soldierData, soldierData.militia,
            soldierParent, this, offset, monsterTag, showDebugLog);

        if (showDebugLog)
            Debug.Log($"[GuardTower] {soldier.name} 소환 (Militia)", this);
    }

    private void OnSoldierDied(GuardSoldier deadSoldier)
    {
        deadSoldier.Died -= OnSoldierDied;
        if (shuttingDown || soldiers == null) return;

        for (int i = 0; i < soldiers.Length; i++)
        {
            if (soldiers[i] != deadSoldier) continue;
            soldiers[i] = null;
            if (isActiveAndEnabled)
                respawnCoroutines[i] = StartCoroutine(CoRespawn(i));
            return;
        }
    }

    private IEnumerator CoRespawn(int index)
    {
        float seconds = soldierData.respawnSeconds;
        seconds = Mathf.Max(0.1f, seconds);

        if (showDebugLog)
            Debug.Log($"[GuardTower] 병사 {index + 1} 사망 → {seconds:0.#}초 후 충원", this);

        yield return new WaitForSeconds(seconds);
        respawnCoroutines[index] = null;

        if (isActiveAndEnabled && soldiers[index] == null)
            SpawnSoldier(index);
    }

    private void OnEnable()
    {
        if (!initialized || soldiers == null || respawnCoroutines == null) return;
        for (int i = 0; i < soldiers.Length; i++)
        {
            if (soldiers[i] == null && respawnCoroutines[i] == null)
                respawnCoroutines[i] = StartCoroutine(CoRespawn(i));
        }
    }

    private void OnDisable()
    {
        EndRallyPlacement();
        if (towerRing != null) towerRing.SetActive(false);
        if (respawnCoroutines == null) return;
        for (int i = 0; i < respawnCoroutines.Length; i++)
        {
            if (respawnCoroutines[i] != null)
                StopCoroutine(respawnCoroutines[i]);
            respawnCoroutines[i] = null;
        }
    }

    private void OnDestroy()
    {
        shuttingDown = true;
        if (rallyOverlay != null) Destroy(rallyOverlay.gameObject);
        if (towerButton != null) towerButton.onClick.RemoveListener(ToggleTowerRing);
        if (rallyButton != null) rallyButton.onClick.RemoveListener(BeginRallyPlacement);
        if (soldiers == null) return;
        foreach (GuardSoldier soldier in soldiers)
        {
            if (soldier == null) continue;
            soldier.Died -= OnSoldierDied;
            Destroy(soldier.gameObject);
        }
    }
}
