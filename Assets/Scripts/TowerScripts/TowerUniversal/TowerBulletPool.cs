using UnityEngine;
using UnityEngine.Pool;

public sealed class TowerBulletPool : MonoBehaviour
{
    private const int MaxRetainedBullets = 64;

    internal ObjectPool<TowerBullet> Pool { get; private set; }

    internal void Initialize(TowerBullet prefab)
    {
        Pool = new ObjectPool<TowerBullet>(
            createFunc: () =>
            {
                TowerBullet bullet = Instantiate(prefab, transform);
                bullet.gameObject.SetActive(false);
                return bullet;
            },
            actionOnDestroy: bullet => Destroy(bullet.gameObject),
            maxSize: MaxRetainedBullets);
    }

    private void OnDestroy()
    {
        // 이 풀에서 만든 투사체는 자식 오브젝트로 함께 제거된다.
        Pool = null;
    }
}
