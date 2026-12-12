using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// References:
//   ObjectPool<T>: https://docs.unity3d.com/ScriptReference/Pool.ObjectPool_1.html
public class EffectPool : MonoBehaviour
{
    [SerializeField] private int defaultCapacity = 5;
    [SerializeField] private int maxSize = 30;

    private readonly Dictionary<ExplosionEffect, ObjectPool<ExplosionEffect>> pools = new();

    public void Play(ExplosionEffect prefab, Vector3 position, float radius)
    {
        ObjectPool<ExplosionEffect> pool = GetPool(prefab);
        ExplosionEffect effect = pool.Get();
        effect.transform.position = position;
        effect.gameObject.SetActive(true);
        effect.Play(radius, () => pool.Release(effect));
    }

    public void Prewarm(ExplosionEffect prefab, int count)
    {
        if (prefab == null) return;
        ObjectPool<ExplosionEffect> pool = GetPool(prefab);
        int missing = count - pool.CountAll;
        if (missing <= 0) return;
        var created = new List<ExplosionEffect>(missing);
        for (int i = 0; i < missing; i++) created.Add(pool.Get());
        foreach (ExplosionEffect e in created) pool.Release(e);
    }

    private ObjectPool<ExplosionEffect> GetPool(ExplosionEffect prefab)
    {
        if (pools.TryGetValue(prefab, out ObjectPool<ExplosionEffect> existing)) return existing;

        ObjectPool<ExplosionEffect> pool = new ObjectPool<ExplosionEffect>(
            createFunc: () =>
            {
                ExplosionEffect e = Instantiate(prefab, transform);
                e.gameObject.SetActive(false);
                return e;
            },
            actionOnGet: null,
            actionOnRelease: e => e.gameObject.SetActive(false),
            actionOnDestroy: e => { if (e != null) Destroy(e.gameObject); },
            collectionCheck: true,
            defaultCapacity: defaultCapacity,
            maxSize: maxSize);

        pools[prefab] = pool;
        return pool;
    }
}
