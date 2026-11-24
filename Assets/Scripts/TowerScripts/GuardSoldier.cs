using System;
using UnityEngine;

public class GuardSoldier : AlliedUnit
{
    public event Action<GuardSoldier> Died;

    private GuardTower tower;
    private Vector2 formationOffset;
    private Predicate<MonsterUnit> canEngage;
    private float nextSearchTime;
    private bool deathNotified;
    private float attackDamageMultiplier = 1f;

    public int CurrentHealth => Health;
    public bool IsDead => isDead;
    protected override float AttackDamageMultiplier => attackDamageMultiplier;

    public void Initialize(GuardTower owner, Vector2 offset, bool enableLog)
    {
        tower = owner;
        formationOffset = offset;
        canEngage = CanKeepOpponent;
        Vector2 spawn = tower.Center + formationOffset * 0.25f;
        transform.position = new Vector3(spawn.x, spawn.y, tower.transform.position.z);
        MoveToFormation();

        if (enableLog)
            Debug.Log($"[GuardSoldier] {name} 생성 | HP {Health} | 공격력 {data.atkMin}~{data.atkMax}", this);
    }

    internal void ApplyUpgrade(float healthMultiplier, float damageMultiplier)
    {
        attackDamageMultiplier = Mathf.Max(1f, damageMultiplier);
        IncreaseHealth(Mathf.RoundToInt(data.health * (Mathf.Max(1f, healthMultiplier) - 1f)));
    }

    public void MoveToFormation()
    {
        if (tower != null)
            MoveTo(tower.GetFormationPosition(formationOffset));
    }

    protected override void TickMovement()
    {
        if (tower == null) return;

        if (!HasMoveOrder && Opponent == null)
        {
            Vector2 home = tower.GetFormationPosition(formationOffset);
            if (((Vector2)WorldPosition - home).sqrMagnitude > 0.000001f)
                MoveTo(home);
        }

        base.TickMovement();
    }

    protected override MonsterUnit FindOpponent()
    {
        if (Time.time < nextSearchTime || DetectionRange <= 0f)
            return null;

        nextSearchTime = Time.time + 0.25f;
        return MonsterUnit.FindClosestAvailable(WorldPosition, float.PositiveInfinity, canEngage);
    }

    protected override bool CanKeepOpponent(Units opponent)
    {
        if (tower == null || !opponent.isActiveAndEnabled)
            return false;

        float radius = Mathf.Max(0f, DetectionRange);
        Vector2 position = opponent.WorldPosition;
        return tower.IsInMovementRange(position) && tower.IsOnRoad(position) &&
               (position - tower.RallyPosition).sqrMagnitude <= radius * radius;
    }

    protected override Vector2 GetCombatPosition()
    {
        Vector2 opponentPosition = Opponent.WorldPosition;
        Vector2 approach = (Vector2)WorldPosition - opponentPosition;
        float meleeRange = Mathf.Max(0f, CombatSpacing);
        return opponentPosition + Vector2.ClampMagnitude(approach, meleeRange);
    }

    protected override Vector2 ConstrainDestination(Vector2 destination) =>
        tower.ClampToMovementRange(destination);

    public void TakeDamage(int amount) => OnDamage(amount, TowerDamageType.Physical);

    public override void OnDie()
    {
        if (isDead) return;

        base.OnDie();
        NotifyDied();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (tower != null && Application.isPlaying)
            NotifyDied();
    }

    private void NotifyDied()
    {
        if (deathNotified) return;

        deathNotified = true;
        Died?.Invoke(this);
    }

    [ContextMenu("Test Kill This Soldier")]
    private void DebugKill()
    {
        if (Application.isPlaying && tower != null)
            OnDie();
    }
}
