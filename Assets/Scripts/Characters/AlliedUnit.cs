using UnityEngine;

public class AlliedUnit : Units
{
    [SerializeField, Min(0f)] private float detectionRange = 2f;
    [SerializeField, Min(0.01f)] private float combatSpacing = 0.5f;

    private Vector2 moveDestination;

    protected override State UnengagedState => State.Ready;

    public void MoveTo(Vector2 destination)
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
            if (detectionRange <= 0f || MoveSpeed <= 0f) return;

            MonsterUnit target = MonsterUnit.FindClosestAvailable(transform.position, detectionRange);
            if (!HandleStateEvent(StateEvent.OpponentFound, target)) return;
        }

        Vector2 formationPosition = (Vector2)Opponent.transform.position - Vector2.right * combatSpacing;
        if (MoveTowards(formationPosition))
            HandleStateEvent(StateEvent.FormationReached);
    }

    private bool MoveTowards(Vector2 destination)
    {
        Vector3 current = transform.position;
        Vector2 next = Vector2.MoveTowards(current, destination, MoveSpeed * Time.deltaTime);
        transform.position = new Vector3(next.x, next.y, current.z);
        return next.Equals(destination);
    }
}
