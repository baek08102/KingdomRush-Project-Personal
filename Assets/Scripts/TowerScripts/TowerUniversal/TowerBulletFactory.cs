using UnityEngine;

public abstract class TowerBulletFactory : ScriptableObject
{
    internal abstract bool CanCreate { get; }

    internal abstract TowerBullet GetProduct(
        Vector3 origin,
        MonsterUnit target,
        int damage,
        TowerDamageType damageType,
        float bulletSpeed,
        float blastRadius,
        BattleSound? impactSound);
}
