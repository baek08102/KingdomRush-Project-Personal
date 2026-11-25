using System.Buffers.Text;
using System.Collections.Generic;
using Dreamteck.Splines;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SplineFollower))]
public class MonsterUnit : Units
{
    private static readonly List<MonsterUnit> ActiveMonsters = new();
    internal static IReadOnlyList<MonsterUnit> ActiveUnits => ActiveMonsters;
    private static readonly int WalkTrigger = Animator.StringToHash("Walk");
    private static readonly int IdleTrigger = Animator.StringToHash("Idle");
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private static readonly int IsDeadParameter = Animator.StringToHash("IsDead");

    [SerializeField, Min(0f)] private float spriteWorldScale = 0.15f;

    private SplineComputer route;
    private SplineFollower follower;
    private Animator animator;
    private Image image;
    private MonsterOverlay overlay;
    private Vector3 routePosition;
    private Vector2 fieldPosition;
    private float lateralOffset;
    private bool routeActive;

    public override Vector3 WorldPosition => overlay != null ? routePosition : base.WorldPosition;
    protected override State UnengagedState => State.Move;

    public override void OnEnable()
    {
        base.OnEnable();
        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.speed = 1f;
        image = GetComponent<Image>();

        follower = GetComponent<SplineFollower>();
        follower.onEndReached += OnRouteEnd;
        follower.onMotionApplied += OnRouteMotion;
        ActiveMonsters.Add(this);
        ApplyRoute();
    }

    protected override void OnDisable()
    {
        ActiveMonsters.Remove(this);
        if (follower != null)
        {
            follower.onEndReached -= OnRouteEnd;
            follower.onMotionApplied -= OnRouteMotion;
            follower.follow = false;
        }

        base.OnDisable();
    }

    public void InitializeRoute(SplineComputer spline, float offset, MonsterOverlay battlefieldOverlay = null)
    {
        route = spline;
        lateralOffset = offset;
        overlay = battlefieldOverlay;
        if (isActiveAndEnabled) ApplyRoute();
    }

    internal static MonsterUnit FindClosestAvailable(Vector2 position, float range,
        System.Predicate<MonsterUnit> canEngage = null)
    {
        MonsterUnit closest = null;
        float closestDistanceSquared = range * range;

        foreach (MonsterUnit monster in ActiveMonsters)
        {
            if (!monster.routeActive || monster.CurrentState != State.Move || monster.Opponent != null ||
                (canEngage != null && !canEngage(monster)))
                continue;

            float distanceSquared = ((Vector2)monster.WorldPosition - position).sqrMagnitude;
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
        ApplyAnimation(state);
    }

    private void ApplyAnimation(State state)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        animator.ResetTrigger(WalkTrigger);
        animator.ResetTrigger(IdleTrigger);
        animator.ResetTrigger(AttackTrigger);
        animator.SetBool(IsDeadParameter, state == State.Die);

        if (state == State.Die)
        {
            animator.speed = 0f;
            return;
        }

        int trigger = state switch
        {
            State.Move when routeActive => WalkTrigger,
            State.Attack => AttackTrigger,
            _ => IdleTrigger,
        };
        animator.SetTrigger(trigger);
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
        follower.motion.applyPosition = overlay == null;
        follower.motion.applyRotation = false;
        follower.motion.offset = new Vector2(lateralOffset, 0f);
        follower.preserveUniformSpeedWithOffset = true;
        follower.RebuildImmediate();
        follower.SetPercent(0.0);
        UpdatePresentation();
        follower.follow = CurrentState == State.Move;
    }

    private void OnRouteMotion()
    {
        if (overlay == null) return;

        SplineSample sample = follower.motion.splineResult;
        routePosition = sample.position + sample.right * (lateralOffset * sample.size);
        fieldPosition = overlay.WorldToFieldPosition(routePosition);
    }

    private void LateUpdate()
    {
        UpdatePresentation();
    }

    private void UpdatePresentation()
    {
        if (!routeActive || overlay == null || image == null || image.sprite == null) return;

        Sprite sprite = image.sprite;
        Vector2 spriteSize = sprite.rect.size;
        RectTransform rect = image.rectTransform;
        rect.pivot = sprite.pivot / spriteSize;
        overlay.Place(rect, fieldPosition, spriteSize * (spriteWorldScale / sprite.pixelsPerUnit));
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
        base.OnDie();
    }
}
