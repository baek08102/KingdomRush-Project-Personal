using System;
using UnityEngine;

public class GuardSoldier : AlliedUnit
{
    public event Action<GuardSoldier> Died;

    private GuardTower tower;
    private Vector2 formationOffset;
    private bool deathNotified;

    public bool IsDead => isDead;
    protected override bool CanEngage => tower != null;
    protected override Vector2? ReturnDestination =>
        tower != null ? tower.GetFormationPosition(formationOffset) : (Vector2?)null;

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
        Destroy(gameObject);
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
