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

    public int Health { get; private set; }
    public bool isDead => CurrentState == State.Die;
    public State CurrentState { get; private set; }
    public virtual Vector3 WorldPosition => transform.position;

    protected Units Opponent { get; private set; }
    protected bool HasMoveOrder { get; private set; }
    protected float MoveSpeed => data != null ? data.moveSpeed : 0f;
    private float AttackInterval => data != null && data.atkSpeed > 0f ? 1f / data.atkSpeed : 0f;
    protected abstract State UnengagedState { get; }

    private float nextAttackTime;
    private int startingHealth;
    private SpriteRenderer bodyRenderer;
    private float previousPositionX;

    public virtual void OnEnable()
    {
        Health = data != null ? data.health : startingHealth;
        HasMoveOrder = false;
        CurrentState = UnengagedState;
        bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        ResetFacingPosition();
    }

    protected virtual void OnDisable()
    {
        ReleaseOpponent();
    }

    protected void Update()
    {
        if (isDead) return;

        if (Opponent != null && !CanKeepOpponent(Opponent))
        {
            ReleaseOpponent();
            ChangeState(UnengagedState);
        }

        if (CurrentState == State.Attack)
            TickAttack();
        else
            TickMovement();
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

    protected virtual bool CanKeepOpponent(Units opponent) => true;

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

        Health = Mathf.Max(0, Health - finalDamage);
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
                    target.CurrentState != State.Move || target.Opponent != null)
                    return false;

                Opponent = target;
                target.Opponent = this;
                target.ChangeState(State.Idle);
                ChangeState(State.Move);
                break;

            case StateEvent.FormationReached:
                if (CurrentState != State.Move || HasMoveOrder || Opponent == null ||
                    Opponent.Opponent != this || !Opponent.isActiveAndEnabled ||
                    Opponent.CurrentState != State.Idle)
                    return false;

                bool faceLeft = WorldPosition.x > Opponent.WorldPosition.x;
                if (bodyRenderer != null)
                    bodyRenderer.flipX = faceLeft;
                if (Opponent.bodyRenderer != null)
                    Opponent.bodyRenderer.flipX = !faceLeft;
                ResetFacingPosition();
                Opponent.ResetFacingPosition();

                Opponent.ChangeState(State.Attack);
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

    private void ReleaseOpponent()
    {
        Units opponent = Opponent;
        Opponent = null;
        if (opponent == null || opponent.Opponent != this) return;

        opponent.Opponent = null;
        opponent.HandleStateEvent(StateEvent.EngagementEnded);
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
            Opponent == null || Opponent.CurrentState != State.Attack)
            return;

        nextAttackTime = Time.time + interval;
        int damage = Random.Range(Mathf.Min(data.atkMin, data.atkMax), Mathf.Max(data.atkMin, data.atkMax) + 1);
        OnAttackPerformed();
        Opponent.OnDamage(damage, TowerDamageType.Physical);
        Debug.Log($"[Units] TickAttack called: 입힌 데미지 {damage}");
    }
}
