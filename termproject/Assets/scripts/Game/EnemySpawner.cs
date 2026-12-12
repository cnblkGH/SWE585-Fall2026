using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// References:
//   ObjectPool<T>:           https://docs.unity3d.com/ScriptReference/Pool.ObjectPool_1.html
//   Random.insideUnitCircle: https://docs.unity3d.com/ScriptReference/Random-insideUnitCircle.html
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Enemies appear at a random spot within this radius of a spawn point.")]
    [SerializeField] private float spawnRadius = 1.5f;
    [SerializeField] private int defaultPoolCapacity = 10;
    [SerializeField] private int maxPoolSize = 50;

    public event Action<Enemy> EnemyKilled;

    private readonly Dictionary<Enemy, ObjectPool<Enemy>> poolByPrefab = new();
    private readonly Dictionary<Enemy, ObjectPool<Enemy>> poolByInstance = new();

    public Enemy Spawn(Enemy prefab)
    {
        Enemy enemy = GetPool(prefab).Get();

        Transform point = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
        Vector2 offset = UnityEngine.Random.insideUnitCircle * spawnRadius;
        Vector3 position = point.position + new Vector3(offset.x, 0f, offset.y);

        enemy.transform.SetPositionAndRotation(position, point.rotation);
        enemy.gameObject.SetActive(true);
        return enemy;
    }

    public void Prewarm(Enemy prefab, int count)
    {
        if (prefab == null) return;
        ObjectPool<Enemy> pool = GetPool(prefab);
        int missing = count - pool.CountAll;
        if (missing <= 0) return;
        var created = new List<Enemy>(missing);
        for (int i = 0; i < missing; i++) created.Add(pool.Get());
        foreach (Enemy e in created) pool.Release(e);
    }

    private ObjectPool<Enemy> GetPool(Enemy prefab)
    {
        if (poolByPrefab.TryGetValue(prefab, out ObjectPool<Enemy> existing)) return existing;

        ObjectPool<Enemy> pool = null;
        pool = new ObjectPool<Enemy>(
            createFunc: () =>
            {
                Enemy e = Instantiate(prefab, transform);
                e.gameObject.SetActive(false);
                e.Killed += OnEnemyKilled;
                e.Despawned += OnEnemyDespawned;
                poolByInstance[e] = pool;
                return e;
            },
            actionOnGet: null,
            actionOnRelease: e => e.gameObject.SetActive(false),
            actionOnDestroy: e => { if (e != null) Destroy(e.gameObject); },
            collectionCheck: true,
            defaultCapacity: defaultPoolCapacity,
            maxSize: maxPoolSize);

        poolByPrefab[prefab] = pool;
        return pool;
    }

    private void OnEnemyKilled(Enemy enemy) => EnemyKilled?.Invoke(enemy);

    private void OnEnemyDespawned(Enemy enemy) => poolByInstance[enemy].Release(enemy);

    private void OnDrawGizmos()
    {
        if (spawnPoints == null) return;
        Gizmos.color = Color.red;
        foreach (Transform p in spawnPoints)
            if (p != null) Gizmos.DrawWireSphere(p.position, spawnRadius);
    }
}
