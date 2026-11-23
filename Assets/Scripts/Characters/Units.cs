using UnityEngine;
using UnityEngine.Serialization;

public abstract class Units : MonoBehaviour, IDamageable
{
    private MonsterData data;

    public int startingHealth;
    public int Health { get; private set; }
    public bool isDead => CurrentState == State.Die;
    public State CurrentState { get; private set; }

    protected Units Opponent { get; private set; }
    protected float MoveSpeed => data != null ? data.moveSpeed : 0f;
    protected abstract State UnengagedState { get; }

    private float nextAttackTime;

    public virtual void OnEnable()
    {
        Health = data != null ? data.health : startingHealth;
        CurrentState = UnengagedState;
    }

    protected virtual void OnDisable()
    {
        ReleaseOpponent();
    }

    protected void Update()
    {
        if (isDead) return;

        if (CurrentState == State.Attack)
            TickAttack();
        else
            TickMovement();
    }

    public virtual void OnDamage(int damage)
    {
        if (isDead || damage <= 0) return;

        Health = Mathf.Max(0, Health - damage);
        if (Health == 0) OnDie();
    }

    public virtual void OnDie()
    {
        if (isDead) return;

        Health = 0;
        ChangeState(State.Die);
        ReleaseOpponent();
    }

    protected bool TryReserveOpponent(Units target)
    {
        if (isDead || Opponent != null || target == null || target == this ||
            !target.isActiveAndEnabled || target.isDead || target.Opponent != null)
            return false;

        Opponent = target;
        target.Opponent = this;
        target.ChangeState(State.Idle);
        ChangeState(State.Move);
        return true;
    }

    protected void BeginCombat()
    {
        if (Opponent == null || Opponent.CurrentState != State.Idle) return;

        Opponent.ChangeState(State.Attack);
        ChangeState(State.Attack);
    }

    protected void ReleaseOpponent()
    {
        Units opponent = Opponent;
        Opponent = null;
        if (opponent == null) return;

        opponent.Opponent = null;
        if (!opponent.isDead && opponent.isActiveAndEnabled)
            opponent.ChangeState(opponent.UnengagedState);
        if (!isDead && isActiveAndEnabled)
            ChangeState(UnengagedState);
    }

    protected void ChangeState(State next)
    {
        if (CurrentState == next || isDead) return;

        CurrentState = next;
        if (next == State.Attack && data != null && data.atkSpeed > 0f)
            nextAttackTime = Time.time + 1f / data.atkSpeed;

        OnStateChanged(next);
    }

    protected virtual void OnStateChanged(State state) { }
    protected virtual void TickMovement() { }

    private void TickAttack()
    {
        if (data == null || data.atkSpeed <= 0f || Time.time < nextAttackTime ||
            Opponent == null || Opponent.CurrentState != State.Attack)
            return;

        nextAttackTime = Time.time + 1f / data.atkSpeed;
        int damage = Random.Range(data.atkMin, data.atkMax + 1);
        Opponent.OnDamage(damage);
    }
}
