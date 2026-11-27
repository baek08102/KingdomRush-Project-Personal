using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;

public sealed class HeroUnit : AlliedUnit
{
    private static readonly int IdleAnimation = Animator.StringToHash("Base Layer.HeroIdle");
    private static readonly int MoveAnimation = Animator.StringToHash("Base Layer.HeroMove");
    private static readonly int AttackAnimation = Animator.StringToHash("Base Layer.HeroAttack");
    private static readonly int DieAnimation = Animator.StringToHash("Base Layer.HeroDie");

    [SerializeField] private GuardRallyRoad road;
    [SerializeField] private SplineComputer route;
    [SerializeField] private Animator animator;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private Transform spawnPoint;
    [SerializeField, Min(0f)] private float respawnDelay = 20f;

    private List<Vector2> waypoints = new();
    private List<Vector2> candidateWaypoints = new();
    private HeroRoadPath roadPath;
    private int nextWaypoint;
    private Units combatTarget;
    private Vector2 combatPosition;
    private float respawnTime;

    private void Start()
    {
        if (road != null)
            roadPath = new HeroRoadPath(road, route);
    }

    public override void OnEnable()
    {
        PlaceAtSpawnPoint();
        base.OnEnable();
        OnStateChanged(CurrentState);
        ShowHealthBar();
    }

    protected override void Update()
    {
        if (!isDead)
        {
            base.Update();
            return;
        }

        if (Time.time >= respawnTime)
        {
            PlaceAtSpawnPoint();
            ResetUnitState();
            ResetFacingPosition();
            OnStateChanged(CurrentState);
            ShowHealthBar();
        }
    }

    public override void OnDamage(int damage, TowerDamageType damageType)
    {
        int previousHealth = Health;
        base.OnDamage(damage, damageType);
        if (!isDead && Health != previousHealth && healthBar != null)
            healthBar.SetHealth(Health, MaxHealth);
    }

    public override void MoveTo(Vector2 destination) => TryMoveTo(destination);

    internal bool TryMoveTo(Vector2 destination)
    {
        if (isDead || !isActiveAndEnabled || MoveSpeed <= 0f || roadPath == null ||
            !roadPath.TryBuild(WorldPosition, destination, candidateWaypoints))
            return false;

        base.MoveTo(destination);
        UseCandidatePath();
        return true;
    }

    protected override MonsterUnit FindOpponent() =>
        MonsterUnit.FindClosestAvailable(WorldPosition, DetectionRange, CanReachCombatPosition);

    private bool CanReachCombatPosition(MonsterUnit monster) =>
        roadPath != null && roadPath.TryBuild(WorldPosition, GetCombatPosition(monster), candidateWaypoints);

    protected override Vector2 GetCombatPosition()
    {
        if (combatTarget != Opponent)
        {
            combatTarget = Opponent;
            combatPosition = base.GetCombatPosition();
        }
        return combatPosition;
    }

    protected override void OnStateChanged(State state)
    {
        if (state == State.Ready || state == State.Die)
        {
            combatTarget = null;
            waypoints.Clear();
        }

        if (state == State.Die)
        {
            respawnTime = Time.time + respawnDelay;
            if (healthBar != null)
                healthBar.gameObject.SetActive(false);
        }

        if (animator != null && animator.isActiveAndEnabled)
        {
            int animation = state switch
            {
                State.Move => MoveAnimation,
                State.Attack => AttackAnimation,
                State.Die => DieAnimation,
                _ => IdleAnimation,
            };
            animator.Play(animation, 0, 0f);
        }
    }

    protected override bool MoveTowards(Vector2 destination)
    {
        Vector3 current = WorldPosition;
        if (waypoints.Count == 0 || !waypoints[^1].Equals(destination))
        {
            if (roadPath == null || !roadPath.TryBuild(current, destination, candidateWaypoints))
                return false;
            UseCandidatePath();
        }

        float remainingDistance = MoveSpeed * Time.deltaTime;
        while (nextWaypoint < waypoints.Count)
        {
            Vector2 target = waypoints[nextWaypoint];
            Vector2 next = Vector2.MoveTowards(current, target, remainingDistance);
            SetMovementPosition(new Vector3(next.x, next.y, current.z));
            if (!next.Equals(target)) return false;

            remainingDistance = Mathf.Max(0f, remainingDistance - Vector2.Distance(current, next));
            current = new Vector3(next.x, next.y, current.z);
            nextWaypoint++;
        }

        waypoints.Clear();
        return true;
    }

    private void UseCandidatePath()
    {
        (waypoints, candidateWaypoints) = (candidateWaypoints, waypoints);
        nextWaypoint = 0;
    }

    private void PlaceAtSpawnPoint()
    {
        if (spawnPoint == null) return;

        Vector3 spawn = spawnPoint.position;
        SetMovementPosition(new Vector3(spawn.x, spawn.y, WorldPosition.z));
    }

    private void ShowHealthBar()
    {
        if (healthBar == null) return;

        healthBar.SetHealth(Health, MaxHealth);
        healthBar.gameObject.SetActive(true);
    }
}
