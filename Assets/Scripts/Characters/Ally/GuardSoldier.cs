using System;
using UnityEngine;

public class GuardSoldier : AlliedUnit
{
    private static readonly int UnitStateParameter = Animator.StringToHash("UnitState");
    private static readonly int IdleAnimation = Animator.StringToHash("Base Layer.Idle");
    private static readonly int WalkAnimation = Animator.StringToHash("Base Layer.Walk");
    private static readonly int AttackAnimation = Animator.StringToHash("Base Layer.Attack");
    private static readonly string[] UpgradeClipSuffixes = { "_Idle", "_Walk", "_Attack", "_Die" };

    public event Action<GuardSoldier> Died;

    private Animator animator;
    private HealthBar healthBar;
    private GuardTower tower;
    private Vector2? deploymentPosition;
    private Vector2 formationOffset;
    private bool deathNotified;
    private bool replayAttackAnimation;
    private Predicate<MonsterUnit> canEngageMonster;
    private Predicate<MonsterUnit> canSupportMonster;
    private float nextSupportSearchTime;
    private float? nextRecoveryTime;
    private float reinforcementExpiry = float.PositiveInfinity;

    public bool IsDead => isDead;
    internal GuardTower OwnerTower => tower;
    protected override bool CanEngage => tower != null || deploymentPosition.HasValue;
    protected override Vector2? ReturnDestination =>
        tower != null ? tower.GetFormationPosition(formationOffset) : deploymentPosition;

    private void Awake()
    {
        TryGetComponent(out animator);
        healthBar = GetComponentInChildren<HealthBar>(true);
        canEngageMonster = monster => tower != null && tower.IsInMovementRange(monster.WorldPosition);
        canSupportMonster = monster => canEngageMonster(monster) && monster.IsEngagedByGuardsFrom(tower);
    }

    public override void OnEnable()
    {
        base.OnEnable();
        UpdateHealthBar();
        OnStateChanged(CurrentState);
    }

    protected override void OnStateChanged(State state)
    {
        nextRecoveryTime = null;

        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return;

        State animationState = state == State.Ready ? State.Idle : state;
        animator.SetInteger(UnitStateParameter, (int)animationState);
    }

    internal void ApplyUpgrade(MonsterData soldierData, RuntimeAnimatorController controller)
    {
        if (isDead || soldierData == null || controller == null || animator == null)
            return;

        ApplyUnitData(soldierData);
        replayAttackAnimation = true;
        animator.runtimeAnimatorController = controller;
        OnStateChanged(CurrentState);
        if (animator.isActiveAndEnabled)
        {
            int animation = CurrentState switch
            {
                State.Move => WalkAnimation,
                State.Attack => AttackAnimation,
                _ => IdleAnimation
            };
            animator.Play(animation, 0, 0f);
            animator.Update(0f);
        }
        UpdateHealthBar();
    }

    internal static bool HasUpgradeAnimations(RuntimeAnimatorController controller)
    {
        if (controller == null) return false;

        AnimationClip[] clips = controller.animationClips;
        foreach (string suffix in UpgradeClipSuffixes)
        {
            if (!Array.Exists(clips, clip => clip != null && clip.name.EndsWith(suffix, StringComparison.Ordinal)))
                return false;
        }

        return true;
    }

    protected override void OnAttackPerformed()
    {
        GameAudio.PlayBattle(BattleSound.AllyAttack, WorldPosition);
        // 한 번만 재생되는 공격 클립은 공격 주기마다 다시 시작한다.
        if (replayAttackAnimation && animator != null && animator.isActiveAndEnabled)
            animator.Play(AttackAnimation, 0, 0f);
    }

    public void Initialize(GuardTower owner, Vector2 offset, bool enableLog)
    {
        tower = owner;
        formationOffset = offset;
        Vector2 spawn = tower.Center + formationOffset * 0.25f;
        transform.position = new Vector3(spawn.x, spawn.y, tower.transform.position.z);
        ResetFacingPosition();
        MoveToFormation();

        if (enableLog)
            Debug.Log($"[GuardSoldier] {name} 생성 | HP {Health} | 공격력 {data.atkMin}~{data.atkMax}", this);
    }

    internal void InitializeReinforcement(Vector2 position, float lifetime)
    {
        deploymentPosition = position;
        reinforcementExpiry = Time.time + lifetime;
        replayAttackAnimation = true;
    }

    public void MoveToFormation()
    {
        if (ReturnDestination is Vector2 destination)
            MoveTo(destination);
    }

    protected override void Update()
    {
        if (!isDead && Time.timeScale > 0f && Time.time >= reinforcementExpiry)
        {
            // OnDisable releases the engagement before the object is destroyed.
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        if (!isDead && IsSupportingOpponent && DetectionRange > 0f && Time.time >= nextSupportSearchTime)
        {
            nextSupportSearchTime = Time.time + 0.25f;
            RedirectSupport(FindOpponent());
        }

        base.Update();
        UpdateRecovery();
    }

    private void UpdateRecovery()
    {
        // Ready is the unengaged state that plays the Idle animation.
        if (data == null || !data.recoverHealthOutOfCombat || CurrentState != State.Ready ||
            HasMoveOrder || Opponent != null || Health >= MaxHealth)
        {
            nextRecoveryTime = null;
            return;
        }

        nextRecoveryTime ??= Time.time + Mathf.Max(0f, data.recoveryDelay);
        if (Time.timeScale <= 0f || Time.time < nextRecoveryTime.Value || !RestoreHealth(data.recoveryAmount))
            return;

        UpdateHealthBar();
        nextRecoveryTime = Health < MaxHealth ? Time.time + Mathf.Max(0.01f, data.recoveryInterval) : (float?)null;
    }

    protected override MonsterUnit FindOpponent() =>
        MonsterUnit.FindClosestAvailable(WorldPosition, DetectionRange,
            deploymentPosition.HasValue ? null : canEngageMonster);

    protected override bool TryEngageOpponent() =>
        base.TryEngageOpponent() ||
        TrySupportOpponent(MonsterUnit.FindClosestAvailable(
            WorldPosition, deploymentPosition.HasValue ? DetectionRange : float.PositiveInfinity,
            deploymentPosition.HasValue ? null : canSupportMonster, forSupport: true));

    public override void OnDamage(int damage, TowerDamageType damageType)
    {
        int previousHealth = Health;
        base.OnDamage(damage, damageType);
        if (!isDead && Health != previousHealth)
        {
            nextRecoveryTime = null;
            UpdateHealthBar();
        }
    }

    public override void OnDie()
    {
        if (isDead) return;

        base.OnDie();
        GameAudio.PlayBattle(BattleSound.AllyDeath, WorldPosition);
        UpdateHealthBar();
        NotifyDied();
        Destroy(gameObject, GetDeathAnimationDuration());
    }

    private void UpdateHealthBar()
    {
        if (healthBar != null)
            healthBar.SetHealth(Health, MaxHealth);
    }

    private float GetDeathAnimationDuration()
    {
        if (animator == null || !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null || animator.speed <= 0f)
            return 0f;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name.EndsWith("Die", StringComparison.Ordinal))
                return clip.length / animator.speed;
        }

        return 0f;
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
