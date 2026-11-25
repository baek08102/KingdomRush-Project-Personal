using UnityEngine;

public class AlliedUnit : Units
{
    [SerializeField, Min(0f)] private float detectionRange = 0.6f;
    [SerializeField, Min(0.01f)] private float combatSpacing = 0.5f;

    private Vector2 moveDestination;

    protected override State UnengagedState => State.Ready;
    protected virtual bool CanEngage => true;
    protected virtual Vector2? ReturnDestination => null;

    public void MoveTo(Vector2 destination)
    {
        if (HandleStateEvent(StateEvent.MoveOrdered))
            moveDestination = destination;
    }

    protected override void TickMovement()
    {
        if (!HasMoveOrder && CurrentState == State.Ready &&
            ReturnDestination is Vector2 home &&
            ((Vector2)WorldPosition - home).sqrMagnitude > 0.000001f)
        {
            MoveTo(home);
        }

        if (HasMoveOrder)
        {
            if (MoveTowards(moveDestination))
                HandleStateEvent(StateEvent.MoveCompleted);

            return;
        }

        if (Opponent == null)
        {
            if (CurrentState != State.Ready || MoveSpeed <= 0f || detectionRange <= 0f || !CanEngage)
                return;

            MonsterUnit target = FindOpponent();
            if (!HandleStateEvent(StateEvent.OpponentFound, target)) return;
        }

        Vector2 formationPosition = GetCombatPosition();
        if (MoveTowards(formationPosition))
            HandleStateEvent(StateEvent.FormationReached);
    }

    protected virtual MonsterUnit FindOpponent() =>
        MonsterUnit.FindClosestAvailable(WorldPosition, detectionRange);

    protected override bool CanKeepOpponent(Units opponent) => CanEngage;

    protected virtual Vector2 GetCombatPosition()
    {
        Vector2 opponentPosition = Opponent.WorldPosition;
        Vector2 approach = (Vector2)WorldPosition - opponentPosition;
        return opponentPosition + Vector2.ClampMagnitude(approach, Mathf.Max(0f, combatSpacing));
    }

    protected virtual void SetMovementPosition(Vector3 position) => transform.position = position;

    private bool MoveTowards(Vector2 destination)
    {
        Vector3 current = WorldPosition;
        Vector2 next = Vector2.MoveTowards(current, destination, MoveSpeed * Time.deltaTime);
        SetMovementPosition(new Vector3(next.x, next.y, current.z));
        return next.Equals(destination);
    }
}
