using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 화살/마법/폭탄 타워의 1차 공격 테스트.
// 능력치는 TowerData 에셋에서 읽고, 실제 피해 적용 및 폭탄 범위 피해는 추후 연결한다.
[ExecuteAlways]
public class AttackTower : MonoBehaviour
{
    [Header("타워 데이터")]
    [SerializeField] private TowerData towerData;

    [Header("공격 범위 디버그")]
    [SerializeField] private Image attackRangeImage;
    [SerializeField] private bool showAttackRange = true;

    [Header("몬스터 탐색")]
    [SerializeField] private string monsterTag = "Monster";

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
        if (towerData.towerType == TowerType.Barracks)
        {
            Debug.LogWarning("[AttackTower] Barracks는 별도의 병사 소환 로직을 사용하세요.", this);
            enabled = false;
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
        if (attackRangeImage == null || towerData == null)
            return;

        RectTransform rangeRect = attackRangeImage.rectTransform;
        float diameter = towerData.attackRange * 2f;

        // 기존 UI Canvas 좌표에 맞춰 원의 지름을 보정한다.
        Canvas canvas = attackRangeImage.canvas;
        Transform canvasTransform = canvas != null ? canvas.rootCanvas.transform : null;
        Vector3 horizontal = rangeRect.TransformVector(Vector3.right);
        Vector3 vertical = rangeRect.TransformVector(Vector3.up);

        if (canvasTransform != null)
        {
            horizontal = canvasTransform.InverseTransformVector(horizontal);
            vertical = canvasTransform.InverseTransformVector(vertical);
        }

        Vector2 size = new Vector2(
            diameter / Mathf.Max(horizontal.magnitude, 0.0001f),
            diameter / Mathf.Max(vertical.magnitude, 0.0001f)
        );

        if (rangeRect.sizeDelta != size)
            rangeRect.sizeDelta = size;

        if (attackRangeImage.enabled != showAttackRange)
            attackRangeImage.enabled = showAttackRange;

        attackRangeImage.raycastTarget = false;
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
            GameObject target = FindTarget();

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

    private GameObject FindTarget()
    {
        GameObject[] monsters;

        try
        {
            monsters = GameObject.FindGameObjectsWithTag(monsterTag);
        }
        catch (UnityException)
        {
            Debug.LogError($"[AttackTower] '{monsterTag}' 태그가 등록되지 않았습니다.", this);
            enabled = false;
            return null;
        }

        GameObject nearestMonster = null;
        float nearestDistance = float.MaxValue;
        Vector2 towerPosition = GetScreenPosition(transform);

        Canvas canvas = GetComponentInParent<Canvas>();
        float canvasScale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;

        foreach (GameObject monster in monsters)
        {
            Vector2 monsterPosition = GetScreenPosition(monster.transform);
            float distance = Vector2.Distance(towerPosition, monsterPosition)
                             / Mathf.Max(canvasScale, 0.01f);

            if (distance <= towerData.attackRange && distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestMonster = monster;
            }
        }

        return nearestMonster;
    }

    private static Vector2 GetScreenPosition(Transform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();

        if (canvas != null && target is RectTransform)
        {
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(uiCamera, target.position);
        }

        Camera mainCamera = Camera.main;
        return mainCamera != null
            ? (Vector2)mainCamera.WorldToScreenPoint(target.position)
            : (Vector2)target.position;
    }

    private void Attack(GameObject target)
    {
        int min = Mathf.Min(towerData.minDamage, towerData.maxDamage);
        int max = Mathf.Max(towerData.minDamage, towerData.maxDamage);
        int damage = Random.Range(min, max + 1);

        if (showDebugLog)
        {
            Debug.Log(
                $"[{towerData.towerType}] 공격 판정! " +
                $"대상: {target.name} | " +
                $"공격력: {damage} | " +
                $"피해 유형: {towerData.damageType} " +
                "(현재는 로그 테스트, 실제 HP 감소 없음)", this);
        }

        // TODO: 몬스터 담당자와 실제 피해 전달 방식 확정 후 연결.
        // TODO: Bomb의 범위 피해는 폭발 위치와 피해 대상 판정 구현 후 추가.
        // TODO: canAttackFlying 판정은 몬스터 타입 정보 연동 후 추가.
    }
}
