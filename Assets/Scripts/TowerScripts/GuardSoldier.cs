using System;
using System.Collections;
using UnityEngine;

// UI Image 프리팹에 붙여 사용하는 병사 AI.
// 병영에서 집결 지점으로 이동한 뒤 주변의 적을 추적하고 공격한다.
[RequireComponent(typeof(RectTransform))]
public class GuardSoldier : MonoBehaviour
{
    public event Action<GuardSoldier> Died;

    private GuardsSoldierData data;
    private RectTransform soldierRect;
    private RectTransform canvasRoot;
    private GuardTower tower;
    private Vector2 formationOffset;
    private string monsterTag;
    private bool showDebugLog;
    private GameObject target;
    private Coroutine battleCoroutine;
    private int currentHealth;
    private int minDamage;
    private int maxDamage;
    private SoldierArmorLevel armor;
    private bool initialized;
    private bool dead;
    private bool deathNotified;
    private bool tagErrorLogged;
    private float nextSearchTime;
    private float nextAttackTime;

    public int CurrentHealth => currentHealth;
    public bool IsDead => dead;

    public void Initialize(
        GuardsSoldierData soldierData,
        GuardsSoldierData.LevelStats stats,
        RectTransform parentCanvas,
        GuardTower owner,
        Vector2 slotOffset,
        string targetTag,
        bool enableLog)
    {
        data = soldierData;
        canvasRoot = parentCanvas;
        tower = owner;
        formationOffset = slotOffset;
        monsterTag = targetTag;
        showDebugLog = enableLog;
        soldierRect = GetComponent<RectTransform>();

        // localPosition 좌표를 Canvas pivot 기준으로 사용한다.
        soldierRect.anchorMin = canvasRoot.pivot;
        soldierRect.anchorMax = canvasRoot.pivot;
        soldierRect.localScale = Vector3.one;
        soldierRect.localPosition = tower.Center + formationOffset;

        currentHealth = stats.health;
        minDamage = stats.minDamage;
        maxDamage = stats.maxDamage;
        armor = stats.armor;
        initialized = true;

        if (showDebugLog)
            Debug.Log($"[GuardSoldier] {name} 생성 | HP {currentHealth} | " +
                      $"공격력 {minDamage}~{maxDamage} | 방어 등급 {armor}", this);

        battleCoroutine = StartCoroutine(CoBattle());
    }

    private IEnumerator CoBattle()
    {
        Vector2 destination = tower.GetFormationPosition(formationOffset);
        bool movingToRally = true;

        while (!dead && tower != null)
        {
            Vector2 rallyLocal = tower.RallyPosition;
            Vector2 formationPosition = tower.GetFormationPosition(formationOffset);
            if (formationPosition != destination)
            {
                destination = formationPosition;
                target = null;
                movingToRally = true;
            }

            if (movingToRally)
            {
                MoveTowards(destination);
                movingToRally = ((Vector2)soldierRect.localPosition - destination).sqrMagnitude > 0.01f;
                yield return null;
                continue;
            }

            if (target != null)
            {
                Vector2 targetPosition = ToCanvasLocal(target.transform);
                if (!target.activeInHierarchy || !tower.IsInMovementRange(targetPosition) ||
                    Vector2.Distance(targetPosition, rallyLocal) > data.detectionRange)
                {
                    target = null;
                }
            }

            if (target == null && Time.time >= nextSearchTime)
            {
                target = FindNearestMonster(rallyLocal);
                nextSearchTime = Time.time + 0.25f;
                if (target != null && showDebugLog)
                    Debug.Log($"[GuardSoldier] {name} 적 발견: {target.name}", this);
            }

            if (target != null)
            {
                Vector2 enemyLocal = ToCanvasLocal(target.transform);
                float distance = Vector2.Distance((Vector2)soldierRect.localPosition, enemyLocal);

                if (distance > data.meleeRange)
                {
                    MoveTowards(enemyLocal);
                }
                else if (Time.time >= nextAttackTime)
                {
                    Attack(target);
                    nextAttackTime = Time.time + Mathf.Max(0.01f, data.attackInterval);
                }
            }
            else
            {
                // 전투 상대가 없으면 집결 지점으로 복귀한다.
                MoveTowards(destination);
            }

            yield return null;
        }
    }

    private GameObject FindNearestMonster(Vector2 rallyLocal)
    {
        GameObject[] monsters;
        try
        {
            monsters = GameObject.FindGameObjectsWithTag(monsterTag);
        }
        catch (UnityException)
        {
            if (!tagErrorLogged)
            {
                Debug.LogError($"[GuardSoldier] '{monsterTag}' 태그를 등록하세요.", this);
                tagErrorLogged = true;
            }
            return null;
        }

        GameObject nearest = null;
        float nearestDistance = float.MaxValue;
        Vector2 myLocal = soldierRect.localPosition;

        foreach (GameObject monster in monsters)
        {
            if (monster == null || !monster.activeInHierarchy) continue;
            IGuardDamageable health = monster.GetComponentInParent<IGuardDamageable>();
            if (health != null && health.IsDead) continue;

            Vector2 enemyLocal = ToCanvasLocal(monster.transform);
            if (!tower.IsInMovementRange(enemyLocal) ||
                Vector2.Distance(enemyLocal, rallyLocal) > data.detectionRange) continue;

            float distance = Vector2.Distance(myLocal, enemyLocal);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = monster;
            }
        }
        return nearest;
    }

    private void MoveTowards(Vector2 localDestination)
    {
        Vector2 current = soldierRect.localPosition;
        Vector2 next = Vector2.MoveTowards(current, localDestination,
            Mathf.Max(0f, data.moveSpeed) * Time.deltaTime);
        soldierRect.localPosition = tower.ClampToMovementRange(next);
    }

    private void Attack(GameObject enemy)
    {
        if (enemy == null) return;

        int damage = UnityEngine.Random.Range(
            Mathf.Min(minDamage, maxDamage), Mathf.Max(minDamage, maxDamage) + 1);
        IGuardDamageable damageable = enemy.GetComponentInParent<IGuardDamageable>();
        bool applied = damageable != null && !damageable.IsDead;

        if (applied)
            damageable.TakePhysicalDamage(damage);

        if (showDebugLog)
            Debug.Log($"[GuardSoldier] {name} → {enemy.name} | " +
                      $"물리 피해 {damage} | " +
                      (applied ? "HP 피해 적용" : "공격 로그 테스트 (몬스터 체력 미연동)"), this);
    }

    // 몬스터의 공격 코드에서 GuardSoldier.TakeDamage(피해량)을 호출하면 된다.
    public void TakeDamage(int amount)
    {
        if (!initialized || dead || amount <= 0) return;
        // 원본 표에 방어 등급별 감소율은 없으므로 아직 수치 감소를 적용하지 않는다.
        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (showDebugLog)
            Debug.Log($"[GuardSoldier] {name} 피격: -{amount}, 남은 HP {currentHealth}", this);
        if (currentHealth == 0) Die();
    }

    private void Die()
    {
        if (dead) return;
        dead = true;
        if (battleCoroutine != null)
            StopCoroutine(battleCoroutine);
        NotifyDied();
        Destroy(gameObject);
    }

    private void NotifyDied()
    {
        if (deathNotified) return;
        deathNotified = true;
        Died?.Invoke(this);
    }

    private void OnDestroy()
    {
        // TakeDamage() 이외의 코드에서 병사를 제거해도 병영이 충원할 수 있게 한다.
        if (initialized && Application.isPlaying && !deathNotified)
            NotifyDied();
    }

    // Screen Space Overlay UI/월드 좌표의 적을 공통 Canvas 좌표로 변환한다.
    private Vector2 ToCanvasLocal(Transform source)
    {
        if (source == null || canvasRoot == null) return Vector2.zero;
        Canvas sourceCanvas = source.GetComponentInParent<Canvas>();
        if (sourceCanvas != null && sourceCanvas.rootCanvas.transform == canvasRoot)
            return canvasRoot.InverseTransformPoint(source.position);

        Vector2 screenPos;

        if (sourceCanvas != null)
        {
            Camera sourceCam = sourceCanvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : sourceCanvas.rootCanvas.worldCamera;
            screenPos = RectTransformUtility.WorldToScreenPoint(sourceCam, source.position);
        }
        else
        {
            Camera worldCam = Camera.main;
            screenPos = worldCam != null
                ? (Vector2)worldCam.WorldToScreenPoint(source.position)
                : (Vector2)source.position;
        }

        Canvas rootCanvas = canvasRoot.GetComponent<Canvas>();
        Camera targetCam = rootCanvas != null &&
            rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRoot, screenPos, targetCam, out Vector2 localPoint);
        return localPoint;
    }

    [ContextMenu("Test Kill This Soldier")]
    private void DebugKill()
    {
        if (Application.isPlaying)
            TakeDamage(Mathf.Max(1, currentHealth));
    }
}
