using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public sealed class TowerBullet : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visual;
    [SerializeField, Min(0f)] private float arcHeight;
    [SerializeField] private bool trackTargetAlongArc;
    [SerializeField] private Sprite impactSprite;

    private const float ImpactDisplayDuration = 0.18f;

    private IObjectPool<TowerBullet> pool;
    private Sprite flightSprite;
    private Vector3 flightVisualPosition;
    private Vector3 flightVisualScale;
    private float impactTimeRemaining;

    private MonsterUnit target;
    private Vector2 origin;
    private Vector2 destination;
    private float speed;
    private float flightDuration;
    private float elapsed;
    private float blastRadius;
    private int damage;
    private TowerDamageType damageType;
    private BattleSound? impactSound;

    private void Awake()
    {
        if (visual == null)
            return;

        flightSprite = visual.sprite;
        flightVisualPosition = visual.transform.localPosition;
        flightVisualScale = visual.transform.localScale;
    }

    internal void Launch(MonsterUnit selectedTarget, int hitDamage, TowerDamageType hitType,
        float worldSpeed, float radius, BattleSound? hitSound, IObjectPool<TowerBullet> ownerPool)
    {
        pool = ownerPool;
        elapsed = 0f;
        target = selectedTarget;
        damage = hitDamage;
        damageType = hitType;
        impactSound = hitSound;
        speed = Mathf.Max(0.01f, worldSpeed);
        blastRadius = Mathf.Max(0f, radius);
        origin = transform.position;
        destination = target.WorldPosition;
        float minimumFlightDuration = arcHeight > 0f && trackTargetAlongArc ? 0.3f : 0.075f;
        flightDuration = Mathf.Max(minimumFlightDuration, Vector2.Distance(origin, destination) / speed);

        if (arcHeight <= 0f)
            Face(destination - origin);
        else if (trackTargetAlongArc)
            Face(destination - origin + Vector2.up * (4f * arcHeight));
    }

    private void Update()
    {
        if (impactTimeRemaining > 0f)
        {
            impactTimeRemaining -= Time.deltaTime;
            if (impactTimeRemaining <= 0f)
                ReturnToPool();
            return;
        }

        if (speed <= 0f)
            return;

        elapsed += Time.deltaTime;
        if (arcHeight > 0f)
        {
            if (trackTargetAlongArc)
            {
                if (AttackTower.CanDamageTarget(target))
                    destination = target.WorldPosition;
                else
                    target = null;
            }

            float progress = Mathf.Clamp01(elapsed / flightDuration);
            Vector2 position = Vector2.Lerp(origin, destination, progress);
            position.y += 4f * arcHeight * progress * (1f - progress);
            // 이번 프레임의 이동 벡터로 조준점 변경까지 회전에 반영한다.
            if (trackTargetAlongArc)
                Face(position - (Vector2)transform.position);
            SetPosition(position);
            if (progress >= 1f)
                Impact();
            return;
        }

        // 추적 중 사라지거나 너무 멀어진 투사체가 씬에 남지 않도록 한다.
        if (elapsed > Mathf.Max(4f, flightDuration + 1f))
        {
            ReturnToPool();
            return;
        }

        if (AttackTower.CanDamageTarget(target))
            destination = target.WorldPosition;
        else
            target = null;

        Vector2 current = transform.position;
        Face(destination - current);
        Vector2 next = Vector2.MoveTowards(current, destination, speed * Time.deltaTime);
        SetPosition(next);
        if (next.Equals(destination))
            Impact();
    }

    private void Impact()
    {
        speed = 0f;
        if (impactSound is BattleSound sound)
            GameAudio.PlayBattle(sound, transform.position);

        if (blastRadius > 0f)
        {
            float radiusSquared = blastRadius * blastRadius;
            var hits = new List<MonsterUnit>();
            foreach (MonsterUnit enemy in MonsterUnit.ActiveUnits)
            {
                if (AttackTower.CanDamageTarget(enemy) &&
                    ((Vector2)enemy.WorldPosition - destination).sqrMagnitude <= radiusSquared)
                    hits.Add(enemy);
            }
            // 피해로 비활성화된 몬스터는 등록 목록에서 빠질 수 있다.
            foreach (MonsterUnit enemy in hits)
                ApplyDamage(enemy);
        }
        else
        {
            if (arcHeight <= 0f || (AttackTower.CanDamageTarget(target) &&
                ((Vector2)target.WorldPosition - destination).sqrMagnitude <= 0.01f))
                ApplyDamage(target);
        }

        if (impactSprite == null || visual == null)
        {
            ReturnToPool();
            return;
        }

        transform.rotation = Quaternion.identity;
        visual.sprite = impactSprite;
        visual.transform.localPosition = Vector3.zero;
        AttackTower.FitWorldSprite(visual, Vector2.one * Mathf.Max(0.4f, blastRadius * 1.6f));
        impactTimeRemaining = ImpactDisplayDuration;
    }

    private void ReturnToPool()
    {
        target = null;
        speed = 0f;
        impactTimeRemaining = 0f;
        gameObject.SetActive(false);

        if (visual != null)
        {
            visual.sprite = flightSprite;
            visual.transform.localPosition = flightVisualPosition;
            visual.transform.localScale = flightVisualScale;
        }

        pool.Release(this);
    }

    private void ApplyDamage(MonsterUnit enemy)
    {
        if (AttackTower.CanDamageTarget(enemy))
            enemy.OnDamage(damage, damageType);
    }

    private void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.000001f)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    private void SetPosition(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
