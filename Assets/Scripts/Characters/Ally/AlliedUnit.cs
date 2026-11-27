using UnityEngine;

public class AlliedUnit : Units
{
    [SerializeField, Min(0f)] private float detectionRange = 0.6f;
    [SerializeField, Min(0.01f)] private float combatSpacing = 0.5f;

    private Vector2 moveDestination;

    protected override State UnengagedState => State.Ready;
    protected float DetectionRange => detectionRange;
    protected virtual bool CanEngage => true;
    protected virtual Vector2? ReturnDestination => null;
    private bool CanAttackFlying => data != null && data.canAttackFlying;

    protected override bool CanEngageTarget(Units target) =>
        target is not MonsterUnit monster || !monster.IsFlying || CanAttackFlying;

    public virtual void MoveTo(Vector2 destination)
    {
        if (HandleStateEvent(StateEvent.MoveOrdered))
            moveDestination = destination;
    }

    protected override void TickMovement()
    {
        if (HasMoveOrder)
        {
            if (MoveTowards(moveDestination))
                HandleStateEvent(StateEvent.MoveCompleted);

            return;
        }

        if (Opponent == null)
        {
            if (CurrentState != State.Ready)
                return;

            if (MoveSpeed <= 0f || detectionRange <= 0f || !CanEngage || !TryEngageOpponent())
            {
                if (ReturnDestination is Vector2 home &&
                    ((Vector2)WorldPosition - home).sqrMagnitude > 0.000001f)
                    MoveTo(home);
                return;
            }
        }

        Vector2 formationPosition = GetCombatPosition();
        if (MoveTowards(formationPosition))
            HandleStateEvent(StateEvent.FormationReached);
    }

    protected virtual MonsterUnit FindOpponent() =>
        FindEngageableMonster(detectionRange);

    protected MonsterUnit FindEngageableMonster(float range,
        System.Predicate<MonsterUnit> canEngage = null, bool forSupport = false) =>
        MonsterUnit.FindClosestAvailable(WorldPosition, range, canEngage, forSupport, CanAttackFlying);

    protected virtual bool TryEngageOpponent() =>
        HandleStateEvent(StateEvent.OpponentFound, FindOpponent());

    protected virtual Vector2 GetCombatPosition() => GetCombatPosition(Opponent);

    protected Vector2 GetCombatPosition(Units opponent)
    {
        Vector2 opponentPosition = opponent.WorldPosition;
        Vector2 approach = (Vector2)WorldPosition - opponentPosition;
        return opponentPosition + Vector2.ClampMagnitude(approach, Mathf.Max(0f, combatSpacing));
    }

    protected virtual void SetMovementPosition(Vector3 position) => transform.position = position;

    protected virtual bool MoveTowards(Vector2 destination)
    {
        Vector3 current = WorldPosition;
        Vector2 next = Vector2.MoveTowards(current, destination, MoveSpeed * Time.deltaTime);
        SetMovementPosition(new Vector3(next.x, next.y, current.z));
        return next.Equals(destination);
    }
}
