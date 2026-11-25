using UnityEngine;

public sealed class TowerBullet : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visual;
    [SerializeField, Min(0f)] private float arcHeight;
    [SerializeField] private Sprite impactSprite;

    private GameObject target;
    private Vector2 origin;
    private Vector2 destination;
    private float speed;
    private float flightDuration;
    private float elapsed;
    private float blastRadius;
    private int damage;
    private TowerDamageType damageType;

    internal void Launch(GameObject selectedTarget, int hitDamage, TowerDamageType hitType,
        float worldSpeed, float radius)
    {
        target = selectedTarget;
        damage = hitDamage;
        damageType = hitType;
        speed = Mathf.Max(0.01f, worldSpeed);
        blastRadius = Mathf.Max(0f, radius);
        origin = transform.position;
        destination = AttackTower.GetTargetPosition(target);
        flightDuration = Mathf.Max(0.075f, Vector2.Distance(origin, destination) / speed);

        if (arcHeight <= 0f)
            Face(destination - origin);

    }

    private void Update()
    {
        if (speed <= 0f)
            return;

        elapsed += Time.deltaTime;
        if (arcHeight > 0f)
        {
            float progress = Mathf.Clamp01(elapsed / flightDuration);
            Vector2 position = Vector2.Lerp(origin, destination, progress);
            position.y += 4f * arcHeight * progress * (1f - progress);
            SetPosition(position);
            if (progress >= 1f)
                Impact();
            return;
        }

        // 추적 중 사라지거나 너무 멀어진 투사체가 씬에 남지 않도록 한다.
        if (elapsed > Mathf.Max(4f, flightDuration + 1f))
        {
            Destroy(gameObject);
            return;
        }

        if (AttackTower.CanDamageTarget(target))
            destination = AttackTower.GetTargetPosition(target);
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
        enabled = false;
        if (blastRadius > 0f)
        {
            float radiusSquared = blastRadius * blastRadius;
            foreach (GameObject enemy in AttackTower.FindDamageableTargets())
            {
                if ((AttackTower.GetTargetPosition(enemy) - destination).sqrMagnitude <= radiusSquared)
                    ApplyDamage(enemy);
            }
        }
        else
        {
            if (arcHeight <= 0f || (AttackTower.CanDamageTarget(target) &&
                (AttackTower.GetTargetPosition(target) - destination).sqrMagnitude <= 0.01f))
                ApplyDamage(target);
        }

        if (impactSprite == null || visual == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.rotation = Quaternion.identity;
        visual.sprite = impactSprite;
        visual.transform.localPosition = Vector3.zero;
        AttackTower.FitWorldSprite(visual, Vector2.one * Mathf.Max(0.4f, blastRadius * 1.6f));
        Destroy(gameObject, 0.18f);
    }

    private void ApplyDamage(GameObject enemy)
    {
        if (AttackTower.CanDamageTarget(enemy) && enemy.TryGetComponent<IDamageable>(out var damageable))
            damageable.OnDamage(damage, damageType);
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
