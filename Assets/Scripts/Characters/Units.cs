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
        Died,
        Disabled,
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

    public virtual void OnEnable()
    {
        Health = data != null ? data.health : startingHealth;
        HasMoveOrder = false;
        CurrentState = UnengagedState;
    }

    protected virtual void OnDisable()
    {
        HandleStateEvent(StateEvent.Disabled);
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

    protected virtual bool CanKeepOpponent(Units opponent) => true;
    protected virtual float AttackDamageMultiplier => 1f;

    protected void IncreaseHealth(int amount)
    {
        if (!isDead && amount > 0)
            Health += amount;
    }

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
        HandleStateEvent(StateEvent.Died);
    }

    protected bool HandleStateEvent(StateEvent stateEvent, Units target = null)
    {
        if (stateEvent != StateEvent.Disabled &&
            (isDead || (!isActiveAndEnabled && stateEvent != StateEvent.Died)))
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

            case StateEvent.Died:
                Health = 0;
                ChangeState(State.Die);
                ReleaseOpponent();
                break;

            case StateEvent.Disabled:
                ReleaseOpponent();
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
        if (!opponent.isDead && opponent.isActiveAndEnabled)
            opponent.ChangeState(opponent.UnengagedState);
    }

    private void ChangeState(State next)
    {
        if (CurrentState == next || isDead) return;

        CurrentState = next;
        if (next == State.Attack && AttackInterval > 0f)
            nextAttackTime = Time.time + AttackInterval;

        OnStateChanged(next);
    }

    protected virtual void OnStateChanged(State state) { }
    protected virtual void TickMovement() { }

    private void TickAttack()
    {
        float interval = AttackInterval;
        if (interval <= 0f || Time.time < nextAttackTime ||
            Opponent == null || Opponent.CurrentState != State.Attack)
            return;

        nextAttackTime = Time.time + interval;
        int damage = Random.Range(Mathf.Min(data.atkMin, data.atkMax), Mathf.Max(data.atkMin, data.atkMax) + 1);
        Opponent.OnDamage(Mathf.RoundToInt(damage * AttackDamageMultiplier), TowerDamageType.Physical);
    }
}
