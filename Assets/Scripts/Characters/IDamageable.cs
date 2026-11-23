using UnityEngine;

public enum State
{
    Idle,
    Move,
    Attack,
    Die,
}

public interface IDamageable
{
    public void OnDamage(int damage);
    public void OnDie();
}
