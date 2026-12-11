using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public abstract class Units : MonoBehaviour, IDamageable
{
    protected enum StateEvent
    {
        OpponentFound,
        FormationReached,
        MoveOrdered,
        MoveCompleted,
        EngagementEnded,
    }

    public MonsterData data;
    [SerializeField] private UnitHitFlash hitFlash;

    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public bool isDead => CurrentState == State.Die;
    public State CurrentState { get; private set; }
    public virtual Vector3 WorldPosition => transform.position;

    protected Units Opponent { get; private set; }
    protected bool IsSupportingOpponent => Opponent != null && Opponent.Opponent != this;
    protected bool HasMoveOrder { get; private set; }
    protected float MoveSpeed => data != null ? data.moveSpeed : 0f;
    private float AttackInterval => data != null && data.atkSpeed > 0f ? 1f / data.atkSpeed : 0f;
    protected abstract State UnengagedState { get; }
    protected virtual bool CanEngageTarget(Units target) => true;

    private float nextAttackTime;
    private List<Units> supportingAttackers;
    private int startingHealth;
    private SpriteRenderer bodyRenderer;
    private float previousPositionX;

    public virtual void OnEnable()
    {
        ResetUnitState();
        bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        ResetFacingPosition();
    }

    protected void ResetUnitState()
    {
        ApplyUnitData(data);
        HasMoveOrder = false;
        CurrentState = UnengagedState;
    }

    protected void ApplyUnitData(MonsterData unitData)
    {
        data = unitData;
        MaxHealth = unitData != null ? unitData.health : startingHealth;
        Health = MaxHealth;
        ValidateEngagement();
    }

    protected virtual void OnDisable()
    {
        ReleaseOpponent();
    }

    protected bool RestoreHealth(int amount)
    {
        if (isDead || !isActiveAndEnabled || amount <= 0 || Health >= MaxHealth)
            return false;

        Health += Mathf.Min(amount, MaxHealth - Health);
        return true;
    }

    protected virtual void Update()
    {
        if (isDead) return;
        ValidateEngagement();

        if (CurrentState == State.Attack)
            TickAttack();
        else
            TickMovement();
    }

    private void ValidateEngagement()
    {
        if (Opponent == null || CanEngageTarget(Opponent)) return;

        ReleaseOpponent();
        HandleStateEvent(StateEvent.EngagementEnded);
    }

    protected void LateUpdate()
    {
        if (bodyRenderer == null) return;

        float positionX = WorldPosition.x;
        float horizontalMovement = positionX - previousPositionX;
        previousPositionX = positionX;

        if (Mathf.Abs(horizontalMovement) > 0.0001f)
            bodyRenderer.flipX = horizontalMovement < 0f;
    }

    protected void ResetFacingPosition() => previousPositionX = WorldPosition.x;

    public virtual void OnDamage(int damage, TowerDamageType damageType)
    {
        if (isDead || damage <= 0) return;

        int defense = damageType switch
        {
            TowerDamageType.Physical => data != null ? data.physicalDefense : 0,
            TowerDamageType.Magic => data != null ? data.magicDefense : 0,
            _ => 0,
        };

        int finalDamage = Mathf.Max(0, damage - Mathf.Max(0, defense));
        if (finalDamage == 0) return;

        int healthBefore = Health;
        Health = Mathf.Max(0, Health - finalDamage);
        if (hitFlash != null && Health < healthBefore)
            hitFlash.Play();

        if (Health == 0) OnDie();
    }

    public virtual void OnDie()
    {
        ChangeState(State.Die);
        Debug.Log($"[Units]: base OnDie called, this unit's Current State is {CurrentState}");
    }

    protected bool HandleStateEvent(StateEvent stateEvent, Units target = null)
    {
        if (isDead || !isActiveAndEnabled)
            return false;

        switch (stateEvent)
        {
            case StateEvent.OpponentFound:
                if (CurrentState != State.Ready || HasMoveOrder || Opponent != null ||
                    target == null || target == this || !target.isActiveAndEnabled ||
                    target.CurrentState != State.Move || target.Opponent != null || !CanEngageTarget(target))
                    return false;

                Opponent = target;
                target.Opponent = this;
                target.ChangeState(State.Idle);
                ChangeState(State.Move);
                break;

            case StateEvent.FormationReached:
                if (CurrentState != State.Move || HasMoveOrder || Opponent == null || !Opponent.isActiveAndEnabled)
                    return false;

                if (IsSupportingOpponent)
                {
                    if (Opponent.CurrentState != State.Idle && Opponent.CurrentState != State.Attack)
                        return false;
                    FaceOpponent();
                }
                else
                {
                    if (Opponent.CurrentState != State.Idle)
                        return false;
                    FaceOpponent();
                    Opponent.FaceOpponent();
                    Opponent.ChangeState(State.Attack);
                }
                ChangeState(State.Attack);
                break;

            case StateEvent.MoveOrdered:
                HasMoveOrder = true;
                ReleaseOpponent();
                ChangeState(State.Move);
                break;

            case StateEvent.MoveCompleted:
                if (!HasMoveOrder) return false;

                HasMoveOrder = false;
                ChangeState(UnengagedState);
                break;

            case StateEvent.EngagementEnded:
                ChangeState(UnengagedState);
                break;

            default:
                return false;
        }

        return true;
    }

    protected bool TrySupportOpponent(Units target)
    {
        if (!isActiveAndEnabled || CurrentState != State.Ready || HasMoveOrder || Opponent != null ||
            target == null || !target.isActiveAndEnabled || target.Opponent == null || !CanEngageTarget(target) ||
            (target.CurrentState != State.Idle && target.CurrentState != State.Attack))
            return false;

        target.supportingAttackers ??= new List<Units>();
        target.supportingAttackers.Add(this);
        Opponent = target;
        ChangeState(State.Move);
        return true;
    }

    protected void RedirectSupport(Units target)
    {
        if (!IsSupportingOpponent || target == null || !CanEngageTarget(target))
            return;

        ReleaseOpponent();
        ChangeState(UnengagedState);
        HandleStateEvent(StateEvent.OpponentFound, target);
    }

    private void ReleaseOpponent()
    {
        Units opponent = Opponent;
        Opponent = null;

        if (supportingAttackers != null)
        {
            foreach (Units supporter in supportingAttackers)
            {
                if (supporter == null || supporter.Opponent != this) continue;
                supporter.Opponent = null;
                supporter.HandleStateEvent(StateEvent.EngagementEnded);
            }
            supportingAttackers.Clear();
        }

        if (opponent == null) return;
        if (opponent.Opponent != this)
        {
            opponent.supportingAttackers?.Remove(this);
            return;
        }

        opponent.Opponent = null;
        if (!opponent.TryPromoteSupporter())
            opponent.HandleStateEvent(StateEvent.EngagementEnded);
    }

    private bool TryPromoteSupporter()
    {
        if (isDead || !isActiveAndEnabled || supportingAttackers == null)
            return false;

        while (supportingAttackers.Count > 0)
        {
            Units supporter = supportingAttackers[0];
            supportingAttackers.RemoveAt(0);
            if (supporter == null || !supporter.isActiveAndEnabled || supporter.isDead || supporter.Opponent != this)
                continue;

            if (!supporter.CanEngageTarget(this))
            {
                supporter.Opponent = null;
                supporter.HandleStateEvent(StateEvent.EngagementEnded);
                continue;
            }

            Opponent = supporter;
            if (supporter.CurrentState == State.Attack)
            {
                FaceOpponent();
                ChangeState(State.Attack);
            }
            else
                ChangeState(State.Idle);

            return true;
        }
        return false;
    }

    private void FaceOpponent()
    {
        if (bodyRenderer != null)
            bodyRenderer.flipX = WorldPosition.x > Opponent.WorldPosition.x;
        ResetFacingPosition();
    }

    private void ChangeState(State next)
    {
        if (CurrentState == next || isDead) return;

        CurrentState = next;
        if (next == State.Die)
            Health = 0;
        else if (next == State.Attack && AttackInterval > 0f)
            nextAttackTime = Time.time + AttackInterval;

        OnStateChanged(next);

        if (next == State.Die)
            ReleaseOpponent();
    }

    protected virtual void OnStateChanged(State state) { }
    protected virtual void OnAttackPerformed() { }
    protected virtual void TickMovement() { }

    private void TickAttack()
    {
        float interval = AttackInterval;
        if (interval <= 0f || Time.time < nextAttackTime ||
            Opponent == null || !Opponent.isActiveAndEnabled ||
            (Opponent.CurrentState != State.Attack && !(IsSupportingOpponent && Opponent.CurrentState == State.Idle)))
            return;

        nextAttackTime = Time.time + interval;
        int damage = Random.Range(Mathf.Min(data.atkMin, data.atkMax), Mathf.Max(data.atkMin, data.atkMax) + 1);
        OnAttackPerformed();
        Opponent.OnDamage(damage, TowerDamageType.Physical);
        Debug.Log($"[Units] TickAttack called: 입힌 데미지 {damage}");
    }
}
