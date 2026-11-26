using System.Collections.Generic;
using Dreamteck.Splines;
using Unity.Collections;
using UnityEngine;

[RequireComponent(typeof(SplineFollower))]
public class MonsterUnit : Units
{
    private static readonly List<MonsterUnit> ActiveMonsters = new();
    internal static IReadOnlyList<MonsterUnit> ActiveUnits => ActiveMonsters;
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private static readonly int IsMovingParameter = Animator.StringToHash("IsMoving");
    private static readonly int IsDeadParameter = Animator.StringToHash("IsDead");

    private SplineComputer route;
    private SplineFollower follower;
    private Animator animator;
    private SpriteRenderer objRenderer;
    private GuardRallyRoad road;
    private float lateralOffset;
    private bool routeActive;
    [SerializeField] private HealthBar healthBar;

    protected override State UnengagedState => State.Move;

    public override void OnEnable()
    {
        base.OnEnable();

        Debug.Log($"[Goblin] Health: {Health} / MaxHealth: {MaxHealth}");

        if (healthBar != null)
            healthBar.SetHealth(Health, MaxHealth);

        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.speed = 1f;

        follower = GetComponent<SplineFollower>();
        follower.onEndReached += OnRouteEnd;
        road = FindFirstObjectByType<GuardRallyRoad>();
        objRenderer = GetComponent<SpriteRenderer>();

        ActiveMonsters.Add(this);
        ApplyRoute();
    }

    protected override void OnDisable()
    {
        ActiveMonsters.Remove(this);
        if (follower != null)
        {
            follower.onEndReached -= OnRouteEnd;
            follower.follow = false;
        }

        base.OnDisable();
    }

    public void InitializeRoute(SplineComputer spline, float offset)
    {
        route = spline;
        lateralOffset = offset;
        if (isActiveAndEnabled) ApplyRoute();
    }

    internal bool IsEngagedByGuardsFrom(GuardTower tower) =>
        Opponent is GuardSoldier guard && guard.OwnerTower == tower;

    internal static MonsterUnit FindClosestAvailable(Vector2 position, float range,
        System.Predicate<MonsterUnit> canEngage = null, bool forSupport = false)
    {
        MonsterUnit closest = null;
        float closestDistanceSquared = range * range;

        foreach (MonsterUnit monster in ActiveMonsters)
        {
            if (!monster.routeActive || !monster.isActiveAndEnabled)
                continue;

            bool eligible = forSupport
                ? monster.Opponent is GuardSoldier && (monster.CurrentState == State.Idle || monster.CurrentState == State.Attack)
                : monster.Opponent == null && monster.CurrentState == State.Move;
            if (!eligible) continue;

            Vector2 monsterPosition = monster.WorldPosition;
            float distanceSquared = (monsterPosition - position).sqrMagnitude;
            if (distanceSquared > closestDistanceSquared ||
                (closest != null && distanceSquared == closestDistanceSquared))
                continue;

            if (monster.road == null || !monster.road.Contains(monsterPosition) ||
                (canEngage != null && !canEngage(monster)))
                continue;

            closest = monster;
            closestDistanceSquared = distanceSquared;
        }

        return closest;
    }

    protected override void OnStateChanged(State state)
    {
        follower.follow = routeActive && state == State.Move;
        ApplyAnimation(state);
    }

    protected override void OnAttackPerformed()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(AttackTrigger);
    }

    private void ApplyAnimation(State state)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        animator.SetBool(IsMovingParameter, state == State.Move && routeActive);
        animator.SetBool(IsDeadParameter, state == State.Die);

        if (state == State.Die)
        {
            animator.ResetTrigger(AttackTrigger);
            animator.speed = 0f;
        }
    }

    private void ApplyRoute()
    {
        follower.autoStartPosition = false;
        follower.follow = false;
        routeActive = route != null && route.pointCount >= 2;
        ApplyAnimation(CurrentState);
        if (!routeActive) return;

        follower.spline = route;
        follower.followMode = SplineFollower.FollowMode.Uniform;
        follower.wrapMode = SplineFollower.Wrap.Default;
        follower.followSpeed = (float)MoveSpeed * 0.1f;
        follower.direction = Spline.Direction.Forward;
        follower.motion.is2D = true;
        follower.motion.applyPosition = true;
        follower.motion.applyRotation = false;
        follower.motion.offset = new Vector2(lateralOffset, 0f);
        follower.preserveUniformSpeedWithOffset = true;
        follower.RebuildImmediate();
        follower.SetPercent(0.0);
        ResetFacingPosition();
        follower.follow = CurrentState == State.Move;
    }

    private void OnRouteEnd(double previousPercent)
    {
        if (!routeActive) return;

        routeActive = false;
        follower.follow = false;
        Destroy(gameObject);
    }


    // test build

    public override void OnDamage(int damage, TowerDamageType damageType)
    {
        base.OnDamage(damage, damageType);

        if (healthBar != null)
            healthBar.SetHealth(Health, MaxHealth);

        Debug.Log($"onDamage called {Health}");
    }

    [ContextMenu("Call OnDamage")]
    private void TestPhysicalDamage()
    {
        OnDamage(10, TowerDamageType.Physical);
    }

    [ContextMenu("Call OnDie")]
    public override void OnDie()
    {
        base.OnDie();
    }
}
