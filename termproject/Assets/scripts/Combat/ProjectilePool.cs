using UnityEngine;
using UnityEngine.Pool;

// References:
//   ObjectPool<T>: https://docs.unity3d.com/ScriptReference/Pool.ObjectPool_1.html
public class ProjectilePool : MonoBehaviour
{
    [SerializeField] private EnemyProjectile prefab;
    [SerializeField] private int defaultCapacity = 20;
    [SerializeField] private int maxSize = 100;

    private ObjectPool<EnemyProjectile> pool;

    private void Awake()
    {
        pool = new ObjectPool<EnemyProjectile>(
            createFunc: () =>
            {
                EnemyProjectile p = Instantiate(prefab, transform);
                p.gameObject.SetActive(false);
                p.Pool = this;
                return p;
            },
            actionOnGet: null,
            actionOnRelease: p => p.gameObject.SetActive(false),
            actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
            collectionCheck: true,
            defaultCapacity: defaultCapacity,
            maxSize: maxSize);
    }

    public EnemyProjectile Launch(Vector3 position, Vector3 velocity, GameObject thrower)
    {
        EnemyProjectile p = pool.Get();
        p.transform.SetPositionAndRotation(position, Quaternion.identity);
        p.gameObject.SetActive(true);
        p.Item.OnThrown(velocity, thrower);
        return p;
    }

    public void Release(EnemyProjectile p) => pool.Release(p);
}
