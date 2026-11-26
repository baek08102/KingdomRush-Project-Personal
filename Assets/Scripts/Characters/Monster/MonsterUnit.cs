using System;
using System.Collections;
using System.Collections.Generic;
using Dreamteck.Splines;
using Unity.Collections;
using UnityEngine;

[RequireComponent(typeof(SplineFollower))]
public class MonsterUnit : Units
{
    public enum ExitReason { Defeated, ReachedEnd, Removed }

    private static readonly List<MonsterUnit> ActiveMonsters = new();
    internal static IReadOnlyList<MonsterUnit> ActiveUnits => ActiveMonsters;
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private static readonly int IsMovingParameter = Animator.StringToHash("IsMoving");
    private static readonly int IsDeadParameter = Animator.StringToHash("IsDead");
    private static readonly int DeathStateTag = Animator.StringToHash("Death");
    private const float DeathTransitionTimeout = 0.5f;
    private const float DeathPoseHoldSeconds = 1f;

    private SplineComputer route;
    private SplineFollower follower;
    private Animator animator;
    private GuardRallyRoad road;
    private float lateralOffset;
    private bool routeActive;
    private bool exitReported;

    public int Reward => data != null ? data.reward : 0;
    public event Action<MonsterUnit, ExitReason> Exited;

    protected override State UnengagedState => State.Move;

    public override void OnEnable()
    {
        exitReported = false;
        base.OnEnable();
        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.speed = 1f;

        follower = GetComponent<SplineFollower>();
        follower.onEndReached += OnRouteEnd;
        road = FindFirstObjectByType<GuardRallyRoad>();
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
        ReportExit(ExitReason.Removed);
    }

    public void InitializeRoute(SplineComputer spline, float offset)
    {
        route = spline;
        lateralOffset = offset;
        if (isActiveAndEnabled) ApplyRoute();
    }

    internal static MonsterUnit FindClosestAvailable(Vector2 position, float range)
    {
        MonsterUnit closest = null;
        float closestDistanceSquared = range * range;

        foreach (MonsterUnit monster in ActiveMonsters)
        {
            if (!monster.routeActive || monster.CurrentState != State.Move || monster.Opponent != null)
                continue;

            Vector2 monsterPosition = monster.WorldPosition;
            float distanceSquared = (monsterPosition - position).sqrMagnitude;
            if (distanceSquared > closestDistanceSquared ||
                (closest != null && distanceSquared == closestDistanceSquared))
                continue;

            if (monster.road == null || !monster.road.Contains(monsterPosition))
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
            animator.ResetTrigger(AttackTrigger);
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
        ReportExit(ExitReason.ReachedEnd);
        Destroy(gameObject);
    }


    // test build

    public override void OnDamage(int damage, TowerDamageType damageType)
    {
        base.OnDamage(damage, damageType);
        Debug.Log($"onDamage called {this.Health}");
    }

    [ContextMenu("Call OnDamage")]
    private void TestPhysicalDamage()
    {
        OnDamage(10, TowerDamageType.Physical);
    }

    [ContextMenu("Call OnDie")]
    public override void OnDie()
    {
        if (isDead) return;
        routeActive = false;
        base.OnDie();
        StartCoroutine(RemoveAfterDeathAnimation());
        ReportExit(ExitReason.Defeated);
    }

    private IEnumerator RemoveAfterDeathAnimation()
    {
        float transitionDeadline = Time.time + DeathTransitionTimeout;
        while (animator != null && animator.isActiveAndEnabled &&
               animator.runtimeAnimatorController != null && animator.speed > 0f)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.tagHash == DeathStateTag ? state.normalizedTime >= 1f : Time.time >= transitionDeadline)
                break;

            yield return null;
        }

        Destroy(gameObject, DeathPoseHoldSeconds);
    }

    private void ReportExit(ExitReason reason)
    {
        if (exitReported) return;
        exitReported = true;
        Exited?.Invoke(this, reason);
    }
}
