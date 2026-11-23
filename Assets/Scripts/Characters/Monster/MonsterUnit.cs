using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;

[RequireComponent(typeof(SplineFollower))]
public abstract class MonsterUnit : Units
{
    private static readonly List<MonsterUnit> ActiveMonsters = new();

    [SerializeField] private SplineComputer route;
    [SerializeField] private float lateralOffset;

    private SplineFollower follower;
    private bool routeActive;

    protected override State UnengagedState => State.Move;

    public override void OnEnable()
    {
        base.OnEnable();
        follower = GetComponent<SplineFollower>();
        follower.onEndReached += OnRouteEnd;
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

    internal static MonsterUnit FindClosestAvailable(Vector2 position, float range)
    {
        MonsterUnit closest = null;
        float closestDistanceSquared = range * range;

        foreach (MonsterUnit monster in ActiveMonsters)
        {
            if (!monster.routeActive || monster.CurrentState != State.Move || monster.Opponent != null)
                continue;

            float distanceSquared = ((Vector2)monster.transform.position - position).sqrMagnitude;
            if (distanceSquared > closestDistanceSquared ||
                (closest != null && distanceSquared == closestDistanceSquared))
                continue;

            closest = monster;
            closestDistanceSquared = distanceSquared;
        }

        return closest;
    }

    protected override void OnStateChanged(State state)
    {
        follower.follow = routeActive && state == State.Move;
    }

    private void ApplyRoute()
    {
        follower.autoStartPosition = false;
        follower.follow = false;
        routeActive = route != null && route.pointCount >= 2;
        if (!routeActive) return;

        follower.spline = route;
        follower.followMode = SplineFollower.FollowMode.Uniform;
        follower.wrapMode = SplineFollower.Wrap.Default;
        follower.followSpeed = MoveSpeed;
        follower.direction = Spline.Direction.Forward;
        follower.motion.is2D = true;
        follower.motion.applyRotation = false;
        follower.motion.offset = new Vector2(lateralOffset, 0f);
        follower.preserveUniformSpeedWithOffset = true;
        follower.RebuildImmediate();
        follower.SetPercent(0.0);
        follower.follow = CurrentState == State.Move;
    }

    private void OnRouteEnd(double previousPercent)
    {
        if (!routeActive) return;

        routeActive = false;
        follower.follow = false;
        Destroy(gameObject);
    }
}
