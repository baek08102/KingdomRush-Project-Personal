using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// GuardTower 프리팹에 붙이는 병사 소환 및 충원 컴포넌트.
// 병사 3명(기본 설정)을 생성하고, 쓰러진 병사를 설정 시간 뒤 충원한다.
public class GuardTower : MonoBehaviour, ITowerDataProvider
{
    [System.Serializable]
    private struct SoldierUpgrade
    {
        [SerializeField] private MonsterData data;
        [SerializeField] private RuntimeAnimatorController controller;

        public bool IsValid => data != null && data.health > 0 && GuardSoldier.HasUpgradeAnimations(controller);

        public void ApplyTo(GuardSoldier soldier) => soldier.ApplyUpgrade(data, controller);
    }

    [Header("병영 데이터")]
    [SerializeField] private TowerData towerData;
    [SerializeField, Range(1, 6)] private int soldierCount = 3;
    [SerializeField, Min(0.1f)] private float respawnSeconds = 10f;
    [SerializeField, Min(0.01f)] private float movementRadius = 2.037037f;
    [SerializeField, Min(0f)] private float formationRadius = 0.2055556f;

    [Header("업그레이드 외형")]
    [SerializeField] private Sprite level2Appearance;
    [SerializeField] private Sprite level3Appearance;
    [SerializeField] private SoldierUpgrade footmen;
    [SerializeField] private SoldierUpgrade knights;

    [Header("프리팹 및 집결 위치")]
    [SerializeField] private GuardSoldier soldierPrefab;
    [SerializeField] private SpriteRenderer worldRange;
    [SerializeField] private SpriteRenderer worldRally;
    [SerializeField] private SpriteRenderer worldInvalidRally;
    [SerializeField, Min(0f)] private float rallyPreviewRotationSpeed = 150f;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    private GuardSoldier[] soldiers;
    private Coroutine[] respawnCoroutines;
    private bool initialized;
    private bool shuttingDown;
    private float invalidIndicatorUntil;
    private Transform rallyPreviewRoot;
    private SpriteRenderer rallyPreview;
    private static GuardTower activeWorldRally;
    private static int worldRallyInputFrame = -1;
    private InputAction pointerPositionAction;
    private InputAction confirmRallyAction;
    private bool confirmRallyRequested;
    private Vector2 worldRallyPosition;
    private GuardRallyRoad road;
    private bool hasRallyPosition;

    private float MovementRadius => Mathf.Max(0.01f, movementRadius);
    private float FormationRadius => Mathf.Clamp(formationRadius, 0f, MovementRadius);
    public TowerData Data => towerData;
    public Vector2 Center => transform.position;
    public Vector2 RallyPosition => worldRallyPosition;
    internal static bool BlocksWorldBuildInput =>
        activeWorldRally != null || worldRallyInputFrame == Time.frameCount;

    public int Level { get; private set; } = 1;
    public bool CanUpgrade => Level < 3 && GetSoldierUpgrade(Level + 1).IsValid &&
        soldierPrefab != null && soldierPrefab.TryGetComponent<Animator>(out _);

    private SoldierUpgrade GetSoldierUpgrade(int level) => level == 2 ? footmen : knights;

    void ITowerDataProvider.Upgrade()
    {
        if (!CanUpgrade) return;

        Level++;
        Sprite appearance = Level == 2 ? level2Appearance : level3Appearance;
        if (appearance != null && transform.Find("Sprite") is Transform art &&
            art.TryGetComponent(out SpriteRenderer renderer))
            renderer.sprite = appearance;

        if (soldiers == null) return;

        SoldierUpgrade upgrade = GetSoldierUpgrade(Level);
        foreach (GuardSoldier soldier in soldiers)
        {
            if (soldier != null && !soldier.IsDead)
                upgrade.ApplyTo(soldier);
        }
    }

    public bool IsInMovementRange(Vector2 position)
    {
        return (position - Center).sqrMagnitude <= MovementRadius * MovementRadius;
    }

    public Vector2 GetFormationPosition(Vector2 offset) => RallyPosition + offset;
    internal bool IsOnRoad(Vector2 position) => road != null && road.Contains(position);

    private void Start()
    {
        if (soldierPrefab == null || soldierPrefab.data == null || worldRally == null)
        {
            Debug.LogError("[GuardTower] Soldier Prefab의 Data와 World Rally를 연결하세요.", this);
            enabled = false;
            return;
        }

        road = FindFirstObjectByType<GuardRallyRoad>();
        if (worldRally.sprite != null)
            AttackTower.FitWorldSprite(worldRally, new Vector2(0.48f, 0.215f));
        if (worldInvalidRally != null && worldInvalidRally.sprite != null)
            AttackTower.FitWorldSprite(worldInvalidRally, Vector2.one * 0.39f);
        SetWorldMarkers(false);

        int count = Mathf.Max(1, soldierCount);
        soldiers = new GuardSoldier[count];
        respawnCoroutines = new Coroutine[count];
        initialized = true;
        if (TryFindInitialRallyPosition(out Vector2 initialRally))
            SetRallyPosition(initialRally);
    }

    private void Update()
    {
        bool confirmRequested = confirmRallyRequested;
        confirmRallyRequested = false;

        if (activeWorldRally == this && !BattleHud.BlocksWorldInput)
            UpdateWorldRally(confirmRequested);
    }

    private void SetRallyPosition(Vector2 position)
    {
        worldRallyPosition = position;
        worldRally.transform.position = new Vector3(position.x, position.y, transform.position.z);
        if (hasRallyPosition)
        {
            foreach (GuardSoldier soldier in soldiers)
            {
                if (soldier != null && !soldier.IsDead)
                    soldier.MoveToFormation();
            }
            return;
        }

        hasRallyPosition = true;
        for (int i = 0; i < soldiers.Length; i++)
            SpawnSoldier(i);
    }

    private bool CanDeployAt(Vector2 position)
    {
        if (!IsOnRoad(position) || !IsInMovementRange(position))
            return false;

        for (int i = 0; i < soldiers.Length; i++)
        {
            Vector2 slot = position + GetSlotOffset(i);
            if (!IsOnRoad(slot) || !IsInMovementRange(slot))
                return false;
        }
        return true;
    }

    private bool TryFindInitialRallyPosition(out Vector2 position)
    {
        position = worldRally.transform.position;
        if (road == null)
            return false;

        if (CanDeployAt(position))
            return true;

        const int directions = 32;
        int steps = Mathf.Max(1, Mathf.CeilToInt(MovementRadius / 0.1f));
        for (int step = 0; step <= steps; step++)
        {
            float radius = MovementRadius * step / steps;
            for (int i = 0; i < directions; i++)
            {
                float angle = 2f * Mathf.PI * i / directions;
                position = Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (CanDeployAt(position))
                    return true;
            }
        }
        return false;
    }
    private void EndRallyPlacement()
    {
        if (activeWorldRally != this)
            return;

        confirmRallyAction.performed -= OnConfirmRally;
        confirmRallyRequested = false;
        activeWorldRally = null;
        worldRallyInputFrame = Time.frameCount;
        SetWorldMarkers(false);
    }


    internal void BeginRallyPlacement()
    {
        if (!initialized || !isActiveAndEnabled || BlocksWorldBuildInput)
            return;

        InputActionAsset actions = InputSystem.actions;
        pointerPositionAction = actions?.FindAction("Battle/PointerPosition");
        confirmRallyAction = actions?.FindAction("Battle/ConfirmRally");
        if (pointerPositionAction == null || confirmRallyAction == null)
        {
            Debug.LogError("[GuardTower] Input Actions의 Battle 맵에 집결지 입력을 설정하세요.", this);
            return;
        }

        confirmRallyAction.performed += OnConfirmRally;
        activeWorldRally = this;
        worldRallyInputFrame = Time.frameCount;
        SetWorldMarkers(true);
        if (rallyPreview == null && worldRally.sprite != null)
            CreateRallyPreview();
    }

    private void CreateRallyPreview()
    {
        rallyPreviewRoot = new GameObject("Rally Preview").transform;
        rallyPreviewRoot.SetParent(transform, false);

        var rotatingRing = new GameObject("Rotating Ring", typeof(SpriteRenderer));
        rotatingRing.transform.SetParent(rallyPreviewRoot, false);
        rallyPreview = rotatingRing.GetComponent<SpriteRenderer>();
        rallyPreview.sprite = worldRally.sprite;
        rallyPreview.sortingLayerName = "Tower";
        rallyPreview.sortingOrder = 130;
        rallyPreview.enabled = false;

        // 원본 타원을 원으로 보정해 회전한 뒤, 부모에서 바닥 원근을 적용한다.
        AttackTower.FitWorldSprite(rallyPreview, Vector2.one * 1.55f);
        rallyPreviewRoot.localScale = new Vector3(1f, 0.56f, 1f);
    }

    private void OnConfirmRally(InputAction.CallbackContext _) => confirmRallyRequested = true;

    private void UpdateWorldRally(bool confirmRequested)
    {
        if (worldInvalidRally != null && Time.unscaledTime >= invalidIndicatorUntil)
            worldInvalidRally.enabled = false;

        Camera camera = Camera.main;
        if (pointerPositionAction.controls.Count == 0 || camera == null)
        {
            if (rallyPreview != null) rallyPreview.enabled = false;
            return;
        }

        Ray ray = camera.ScreenPointToRay(pointerPositionAction.ReadValue<Vector2>());
        if (!new Plane(Vector3.forward, transform.position).Raycast(ray, out float distance))
        {
            if (rallyPreview != null) rallyPreview.enabled = false;
            return;
        }

        Vector3 position = ray.GetPoint(distance);
        bool canDeploy = CanDeployAt(position);
        if (rallyPreview != null)
        {
            rallyPreviewRoot.position = position;
            rallyPreview.transform.Rotate(0f, 0f, -rallyPreviewRotationSpeed * Time.unscaledDeltaTime);
            rallyPreview.color = new Color(1f, 1f, 1f, canDeploy ? 1f : 0.35f);
            rallyPreview.enabled = true;
        }

        if (worldRallyInputFrame == Time.frameCount || !confirmRequested)
            return;

        if (!canDeploy)
        {
            if (worldInvalidRally != null)
            {
                worldInvalidRally.transform.position = position;
                worldInvalidRally.enabled = true;
                invalidIndicatorUntil = Time.unscaledTime + 0.65f;
            }
            return;
        }

        SetRallyPosition(position);
        EndRallyPlacement();
    }

    private void SetWorldMarkers(bool visible)
    {
        worldRally.enabled = visible && hasRallyPosition;
        if (worldRange != null)
        {
            worldRange.enabled = visible && worldRange.sprite != null;
            if (worldRange.enabled)
                AttackTower.FitWorldSprite(worldRange, Vector2.one * (2f * MovementRadius));
        }
        if (!visible && worldInvalidRally != null)
            worldInvalidRally.enabled = false;
        if (!visible && rallyPreview != null)
            rallyPreview.enabled = false;
    }

    private void SpawnSoldier(int index)
    {
        GuardSoldier soldier = Instantiate(soldierPrefab);
        if (!soldier.gameObject.activeSelf)
            soldier.gameObject.SetActive(true);
        if (Level > 1)
            GetSoldierUpgrade(Level).ApplyTo(soldier);
        soldier.name = $"GuardSoldier_{index + 1}";
        soldiers[index] = soldier;
        soldier.Died += OnSoldierDied;
        Vector2 offset = GetSlotOffset(index);
        soldier.Initialize(this, offset, showDebugLog);

        if (showDebugLog)
            Debug.Log($"[GuardTower] {soldier.name} 소환 (Lv.{Level})", this);
    }

    private Vector2 GetSlotOffset(int index)
    {
        if (soldiers.Length == 1)
            return Vector2.zero;

        float angle = Mathf.PI * 0.5f - 2f * Mathf.PI * index / soldiers.Length;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * FormationRadius;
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
        float seconds = Mathf.Max(0.1f, respawnSeconds);

        if (showDebugLog)
            Debug.Log($"[GuardTower] 병사 {index + 1} 사망 → {seconds:0.#}초 후 충원", this);

        yield return new WaitForSeconds(seconds);
        respawnCoroutines[index] = null;

        if (isActiveAndEnabled && soldiers[index] == null)
            SpawnSoldier(index);
    }

    private void OnEnable()
    {
        if (!initialized || !hasRallyPosition || soldiers == null || respawnCoroutines == null) return;
        for (int i = 0; i < soldiers.Length; i++)
        {
            if (soldiers[i] == null && respawnCoroutines[i] == null)
                respawnCoroutines[i] = StartCoroutine(CoRespawn(i));
        }
    }

    private void OnDisable()
    {
        EndRallyPlacement();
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
        if (soldiers == null) return;
        foreach (GuardSoldier soldier in soldiers)
        {
            if (soldier == null) continue;
            soldier.Died -= OnSoldierDied;
            Destroy(soldier.gameObject);
        }
    }
}
