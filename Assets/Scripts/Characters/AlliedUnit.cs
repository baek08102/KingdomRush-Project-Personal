using UnityEngine;

public class AlliedUnit : Units
{
    [SerializeField, Min(0f)] private float detectionRange = 2f;
    [SerializeField, Min(0.01f)] private float combatSpacing = 0.5f;

    private bool hasMoveOrder;
    private Vector2 moveDestination;

    protected override State UnengagedState => hasMoveOrder ? State.Move : State.Ready;

    public override void OnEnable()
    {
        hasMoveOrder = false;
        base.OnEnable();
    }

    public void MoveTo(Vector2 destination)
    {
        if (isDead || !isActiveAndEnabled) return;

        moveDestination = destination;
        hasMoveOrder = true;
        ReleaseOpponent();
        ChangeState(State.Move);
    }

    protected override void TickMovement()
    {
        if (hasMoveOrder)
        {
            if (MoveTowards(moveDestination))
            {
                hasMoveOrder = false;
                ChangeState(State.Ready);
            }

            return;
        }

        if (Opponent == null)
        {
            if (detectionRange <= 0f || MoveSpeed <= 0f) return;

            MonsterUnit target = MonsterUnit.FindClosestAvailable(transform.position, detectionRange);
            if (!TryReserveOpponent(target)) return;
        }

        Vector2 formationPosition = (Vector2)Opponent.transform.position - Vector2.right * combatSpacing;
        if (MoveTowards(formationPosition))
            BeginCombat();
    }

    private bool MoveTowards(Vector2 destination)
    {
        Vector3 current = transform.position;
        Vector2 next = Vector2.MoveTowards(current, destination, MoveSpeed * Time.deltaTime);
        transform.position = new Vector3(next.x, next.y, current.z);
        return next.Equals(destination);
    }
}
