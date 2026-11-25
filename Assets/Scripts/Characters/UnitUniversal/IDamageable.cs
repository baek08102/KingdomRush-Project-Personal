using UnityEngine;

public interface IDamageable
{
    public void OnDamage(int damage, TowerDamageType damageType);
    public void OnDie();
}
