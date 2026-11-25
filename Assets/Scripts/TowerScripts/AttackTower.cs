using System.Collections;
using UnityEngine;

// 화살, 마법, 폭탄 타워의 월드 사거리와 공격을 관리한다.
[ExecuteAlways]
public class AttackTower : MonoBehaviour
{
    [Header("타워 데이터")]
    [SerializeField] private TowerData towerData;
    [SerializeField] private Transform firePoint;

    [Header("공격 범위 디버그")]
    [SerializeField] private SpriteRenderer attackRangeRenderer;
    [SerializeField] private bool showAttackRange = true;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    private Coroutine attackCoroutine;

    private void OnEnable()
    {
        UpdateAttackRangeVisual();

        // ExecuteAlways가 있어도 에디터에서 공격 코루틴은 시작하지 않는다.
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

        if (towerData.bulletPrefab == null)
        {
            Debug.LogError("[AttackTower] Tower Data의 Bullet Prefab을 연결하세요.", this);
            return;
        }

        attackCoroutine = StartCoroutine(CoAttack());
    }

    private void Update()
    {
        // 기존 Prefab Mode / Inspector에서 범위 원이 갱신되던 동작 유지.
        UpdateAttackRangeVisual();
    }

    private void OnDisable()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
    }

    private void UpdateAttackRangeVisual()
    {
        if (towerData == null || attackRangeRenderer == null)
            return;

        attackRangeRenderer.enabled = showAttackRange && attackRangeRenderer.sprite != null && WorldAttackRadius > 0f;
        if (attackRangeRenderer.enabled)
            FitWorldSprite(attackRangeRenderer, Vector2.one * (2f * WorldAttackRadius));
    }

    private IEnumerator CoAttack()
    {
        if (showDebugLog)
        {
            Debug.Log(
                $"[{towerData.towerType}] 타워 활성화 | " +
                $"비용: {towerData.buildCost}G | " +
                $"공격력: {towerData.minDamage}~{towerData.maxDamage} | " +
                $"공격 주기: {towerData.attackInterval}초 | " +
                $"피해 유형: {towerData.damageType}", this);
        }

        while (true)
        {
            MonsterUnit target = FindTarget();

            if (target != null)
            {
                Attack(target);
                yield return new WaitForSeconds(Mathf.Max(0.01f, towerData.attackInterval));
            }
            else
            {
                yield return new WaitForSeconds(0.2f);
            }
        }
    }

    private float WorldAttackRadius => Mathf.Max(0f, towerData.attackRange);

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
        int min = Mathf.Min(towerData.minDamage, towerData.maxDamage);
        int max = Mathf.Max(towerData.minDamage, towerData.maxDamage);
        int damage = Random.Range(min, max + 1);
        if (!CanDamageTarget(target) || towerData.bulletPrefab == null)
            return;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        TowerBullet bullet = Instantiate(towerData.bulletPrefab, origin, Quaternion.identity);
        bullet.Launch(target, damage, towerData.damageType, towerData.bulletSpeed, towerData.blastRadius);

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
