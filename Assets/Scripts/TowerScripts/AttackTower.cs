
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class AttackTower : MonoBehaviour
{
    [Header("타워 종류")]
    [SerializeField] private TowerType towerType = TowerType.Arrow;

    [Header("공격 범위 디버그")]
    [SerializeField] private Image attackRangeImage;
    [SerializeField] private bool showAttackRange = true;

    [Header("타워 능력치")]
    [SerializeField] private int buildCost;
    [SerializeField] private int minDamage;
    [SerializeField] private int maxDamage;
    [SerializeField] private float attackInterval;
    [Min(0f)]
    [SerializeField] private float attackRange = 220f;

    [Header("몬스터 탐색")]
    [SerializeField] private string monsterTag = "Monster";

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    private Coroutine attackCoroutine;

    private void Awake()
    {
        InitTowerStats();
    }

    private void OnValidate()
    {
        InitTowerStats();
    }

    private void OnEnable()
    {
        UpdateAttackRangeVisual();

        if (Application.IsPlaying(gameObject))
        {
            attackCoroutine = StartCoroutine(CoAttack());
        }
    }

    private void Update()
    {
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

    private void InitTowerStats()
    {
        switch (towerType)
        {
            case TowerType.Arrow:
                buildCost = 70;
                minDamage = 4;
                maxDamage = 6;
                attackInterval = 0.8f;
                break;

            case TowerType.Magic:
                buildCost = 100;
                minDamage = 9;
                maxDamage = 17;
                attackInterval = 1.5f;
                break;

            case TowerType.Bomb:
                buildCost = 125;
                minDamage = 8;
                maxDamage = 15;
                attackInterval = 3f;
                break;

            case TowerType.Barracks:
                break;
        }
    }

    private void UpdateAttackRangeVisual()
    {
        if (attackRangeImage == null)
        {
            return;
        }

        RectTransform rangeRect = attackRangeImage.rectTransform;

        float diameter = attackRange * 2f;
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
        {
            rangeRect.sizeDelta = size;
        }

        if (attackRangeImage.enabled != showAttackRange)
        {
            attackRangeImage.enabled = showAttackRange;
        }
    }

    private IEnumerator CoAttack()
    {
        if (showDebugLog)
        {
            Debug.Log(
                $"[{towerType}] 타워 활성화 | " +
                $"비용: {buildCost}G | " +
                $"공격력: {minDamage}~{maxDamage} | " +
                $"공격 주기: {attackInterval}초"
            );
        }

        while (true)
        {
            GameObject target = FindTarget();

            if (target != null)
            {
                Attack(target);

                yield return new WaitForSeconds(attackInterval);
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
            Debug.LogError(
                $"[AttackTower] '{monsterTag}' 태그가 등록되지 않았습니다.",
                this
            );
            enabled = false;
            return null;
        }

        GameObject nearestMonster = null;
        float nearestDistance = float.MaxValue;

        Vector2 towerPosition = GetScreenPosition(transform);

        Canvas canvas = GetComponentInParent<Canvas>();
        float canvasScale = canvas != null
            ? canvas.rootCanvas.scaleFactor
            : 1f;

        foreach (GameObject monster in monsters)
        {
            Vector2 monsterPosition =
                GetScreenPosition(monster.transform);

            float distance = Vector2.Distance(
                towerPosition,
                monsterPosition
            ) / Mathf.Max(canvasScale, 0.01f);

            if (distance <= attackRange &&
                distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestMonster = monster;
            }
        }

        return nearestMonster;
    }

    private Vector2 GetScreenPosition(Transform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();

        if (canvas != null && target is RectTransform)
        {
            Camera uiCamera =
                canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : canvas.worldCamera;

            return RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                target.position
            );
        }

        Camera mainCamera = Camera.main;

        if (mainCamera != null)
        {
            return mainCamera.WorldToScreenPoint(target.position);
        }

        return target.position;
    }

    private void Attack(GameObject target)
    {
        int damage = Random.Range(minDamage, maxDamage + 1);

        TowerDamageType damageType =
            towerType == TowerType.Magic
            ? TowerDamageType.Magic
            : TowerDamageType.Physical;

        if (showDebugLog)
        {
            Debug.Log(
                $"[{towerType}] 공격 성공! " +
                $"대상: {target.name} | " +
                $"공격력: {damage} | " +
                $"피해 유형: {damageType}",
                this
            );
        }
    }
}
