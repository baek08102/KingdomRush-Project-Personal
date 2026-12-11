using UnityEngine;

// 화살, 마법, 폭탄 타워의 월드 사거리와 공격을 관리한다.
[ExecuteAlways]
public class AttackTower : MonoBehaviour, ITowerDataProvider
{
    [Header("타워 데이터")]
    [SerializeField] private TowerData towerData;
    [SerializeField] private Transform firePoint;

    public TowerData Data => towerData;

    [Header("업그레이드 외형")]
    [SerializeField] private Sprite level2Appearance;
    [SerializeField] private Sprite level3Appearance;

    [Header("공격 범위 디버그")]
    [SerializeField] private SpriteRenderer attackRangeRenderer;
    [SerializeField] private bool showAttackRange = true;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    private const float TargetRetryInterval = 0.2f;

    private bool attackTimerActive;
    private float lastAttackTime;
    private float nextTargetSearchTime;
    private bool rangeSelected;
    public int Level { get; private set; } = 1;
    public bool CanUpgrade => towerData != null && towerData.towerType != TowerType.Guard &&
        Level < 3 && towerData.GetLevelStats(Level + 1).attackInterval > 0f;

    void ITowerDataProvider.Upgrade()
    {
        if (!CanUpgrade) return;

        Level++;
        Sprite appearance = Level == 2 ? level2Appearance : level3Appearance;

        if (appearance != null && transform.Find("Sprite") is Transform art &&
            art.TryGetComponent(out SpriteRenderer renderer))
            renderer.sprite = appearance;

        UpdateAttackRangeVisual();
    }

    private void OnEnable()
    {
        UpdateAttackRangeVisual();

        // ExecuteAlways가 있어도 에디터에서 공격 타이머는 시작하지 않는다.
        if (!Application.IsPlaying(gameObject))
            return;

        if (towerData == null)
        {
            Debug.LogError("[AttackTower] Tower Data 에셋을 연결하세요.", this);
            enabled = false;
            return;
        }

        // 경비병은 별도 소환 스크립트로 구현한다.
        if (towerData.towerType == TowerType.Guard)
        {
            Debug.LogWarning("[AttackTower] Guard는 별도의 병사 소환 로직을 사용하세요.", this);
            enabled = false;
            return;
        }

        if (towerData.bulletFactory == null || !towerData.bulletFactory.CanCreate)
        {
            Debug.LogError("[AttackTower] 유효한 Bullet Factory를 Tower Data에 연결하세요.", this);
            return;
        }

        lastAttackTime = float.NegativeInfinity;
        nextTargetSearchTime = Time.time;
        attackTimerActive = true;

        if (showDebugLog)
        {
            Debug.Log(
                $"[{towerData.towerType}] 타워 활성화 | " +
                $"비용: {towerData.BuildCost}G | " +
                $"공격력: {towerData.minDamage}~{towerData.maxDamage} | " +
                $"공격 주기: {towerData.attackInterval}초 | " +
                $"피해 유형: {towerData.damageType}", this);
        }

        UpdateAttackTimer();
    }

    private void Update()
    {
        // 기존 Prefab Mode / Inspector에서 범위 원이 갱신되던 동작 유지.
        UpdateAttackRangeVisual();
        UpdateAttackTimer();
    }

    private void OnDisable()
    {
        attackTimerActive = false;
    }

    private void UpdateAttackTimer()
    {
        if (!attackTimerActive || !Application.IsPlaying(gameObject) || Time.timeScale <= 0f)
            return;

        float now = Time.time;
        if (now < nextTargetSearchTime)
            return;

        // 대기 중에도 현재 레벨의 공격 주기를 적용한다.
        float attackInterval = Mathf.Max(0.01f, towerData.GetLevelStats(Level).attackInterval);
        if (now < lastAttackTime + attackInterval)
            return;

        MonsterUnit target = FindTarget();
        if (target == null)
        {
            nextTargetSearchTime = now + TargetRetryInterval;
            return;
        }

        Attack(target);
        lastAttackTime = now;
    }

    private void UpdateAttackRangeVisual()
    {
        if (towerData == null || attackRangeRenderer == null)
            return;

        bool visible = Application.IsPlaying(gameObject) ? rangeSelected : showAttackRange;
        attackRangeRenderer.enabled = visible && attackRangeRenderer.sprite != null && WorldAttackRadius > 0f;
        if (attackRangeRenderer.enabled)
            FitWorldSprite(attackRangeRenderer, Vector2.one * (2f * WorldAttackRadius));
    }

    internal void SetRangeSelected(bool selected)
    {
        rangeSelected = selected;
        UpdateAttackRangeVisual();
    }

    private float WorldAttackRadius => Mathf.Max(0f, towerData.GetLevelStats(Level).attackRange);

    private MonsterUnit FindTarget()
    {
        MonsterUnit nearest = null;
        Vector2 towerPosition = transform.position;
        float nearestDistance = WorldAttackRadius * WorldAttackRadius;
        if (nearestDistance <= 0f)
            return null;

        foreach (MonsterUnit target in MonsterUnit.ActiveUnits)
        {
            if (!CanDamageTarget(target))
                continue;

            Vector2 position = target.WorldPosition;
            float distance = (position - towerPosition).sqrMagnitude;
            if (distance > nearestDistance)
                continue;

            nearestDistance = distance;
            nearest = target;
        }
        return nearest;
    }

    internal static bool CanDamageTarget(MonsterUnit target) =>
        target != null && target.isActiveAndEnabled && !target.isDead;

    internal static void FitWorldSprite(SpriteRenderer renderer, Vector2 size)
    {
        Transform visual = renderer.transform;
        Vector3 scale = visual.parent != null ? visual.parent.lossyScale : Vector3.one;
        Vector2 bounds = (Vector2)renderer.sprite.bounds.size *
            new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        if (bounds.x <= 0f || bounds.y <= 0f)
            return;

        Vector2 fitted = size / bounds;
        var localScale = new Vector3(fitted.x, fitted.y, visual.localScale.z);
        if (visual.localScale != localScale)
            visual.localScale = localScale;
    }

    private void Attack(MonsterUnit target)
    {
        TowerData.LevelStats stats = towerData.GetLevelStats(Level);
        int min = Mathf.Min(stats.minDamage, stats.maxDamage);
        int max = Mathf.Max(stats.minDamage, stats.maxDamage);
        int damage = Random.Range(min, max + 1);
        TowerBulletFactory factory = towerData.bulletFactory;
        if (!CanDamageTarget(target) || factory == null || !factory.CanCreate)
            return;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        BattleSound? impactSound = towerData.towerType == TowerType.Bomb ? BattleSound.BombImpact : null;
        factory.GetProduct(origin, target, damage,
            towerData.damageType, towerData.bulletSpeed, towerData.blastRadius, impactSound);

        switch (towerData.towerType)
        {
            case TowerType.Arrow:
                GameAudio.PlayBattle(BattleSound.ArrowLaunch, origin);
                break;
            case TowerType.Magic:
                GameAudio.PlayBattle(BattleSound.MagicLaunch, origin);
                break;
            case TowerType.Bomb:
                GameAudio.PlayBattle(BattleSound.BombLaunch, origin);
                break;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[{towerData.towerType}] 투사체 발사 | " +
                $"대상: {target.name} | " +
                $"공격력: {damage} | " +
                $"피해 유형: {towerData.damageType}", this);
        }

        // TODO: canAttackFlying 판정은 몬스터 타입 정보 연동 후 추가.
    }
}
