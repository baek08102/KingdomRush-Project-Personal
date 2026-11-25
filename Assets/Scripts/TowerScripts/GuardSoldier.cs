using System;
using UnityEngine;

public class GuardSoldier : AlliedUnit
{
    private static readonly int UnitStateParameter = Animator.StringToHash("UnitState");

    public event Action<GuardSoldier> Died;

    private Animator animator;
    private GuardTower tower;
    private Vector2 formationOffset;
    private bool deathNotified;

    public bool IsDead => isDead;
    protected override bool CanEngage => tower != null;
    protected override Vector2? ReturnDestination =>
        tower != null ? tower.GetFormationPosition(formationOffset) : (Vector2?)null;

    private void Awake()
    {
        TryGetComponent(out animator);
    }

    public override void OnEnable()
    {
        base.OnEnable();
        OnStateChanged(CurrentState);
    }

    protected override void OnStateChanged(State state)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return;

        State animationState = state == State.Ready ? State.Idle : state;
        animator.SetInteger(UnitStateParameter, (int)animationState);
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

    public void MoveToFormation()
    {
        if (ReturnDestination is Vector2 destination)
            MoveTo(destination);
    }

    public override void OnDie()
    {
        if (isDead) return;

        base.OnDie();
        NotifyDied();
        Destroy(gameObject, GetDeathAnimationDuration());
    }

    private float GetDeathAnimationDuration()
    {
        if (animator == null || !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null || animator.speed <= 0f)
            return 0f;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name == "GuardDie")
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
