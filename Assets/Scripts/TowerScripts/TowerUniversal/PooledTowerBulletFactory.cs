using UnityEngine;
using UnityEngine.Pool;

[CreateAssetMenu(fileName = "PooledTowerBulletFactory", menuName = "Kingdom Rush/Pooled Tower Bullet Factory")]
public sealed class PooledTowerBulletFactory : TowerBulletFactory
{
    [SerializeField] private TowerBullet prefab;

    private TowerBulletPool scenePool;

    internal override bool CanCreate => prefab != null;

    internal override TowerBullet GetProduct(
        Vector3 origin,
        MonsterUnit target,
        int damage,
        TowerDamageType damageType,
        float bulletSpeed,
        float blastRadius,
        BattleSound? impactSound)
    {
        ObjectPool<TowerBullet> pool = GetPool();
        TowerBullet bullet = pool.Get();
        bullet.transform.SetPositionAndRotation(origin, Quaternion.identity);
        bullet.Launch(target, damage, damageType, bulletSpeed, blastRadius, impactSound, pool);
        bullet.gameObject.SetActive(true);
        return bullet;
    }

    private ObjectPool<TowerBullet> GetPool()
    {
        if (scenePool == null)
        {
            var poolObject = new GameObject($"{name} Pool");
            scenePool = poolObject.AddComponent<TowerBulletPool>();
            scenePool.Initialize(prefab);
        }

        return scenePool.Pool;
    }
}
