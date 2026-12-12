using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// References:
//   Physics.OverlapSphereNonAlloc: https://docs.unity3d.com/ScriptReference/Physics.OverlapSphereNonAlloc.html
//   Rigidbody.AddExplosionForce:   https://docs.unity3d.com/ScriptReference/Rigidbody.AddExplosionForce.html
//   Bounds.ClosestPoint:           https://docs.unity3d.com/ScriptReference/Bounds.ClosestPoint.html
[RequireComponent(typeof(Throwable))]
public class ExplosiveBarrel : MonoBehaviour
{
    [Tooltip("A thrown barrel hitting something at least this fast (m/s) explodes.")]
    [SerializeField] private float triggerSpeed = 6f;
    [SerializeField] private float radius = 4f;
    [Tooltip("Damage at the centre; it falls off linearly to edgeDamageFraction x this at the edge.")]
    [SerializeField] private float maxDamage = 50f;
    [Range(0f, 1f)]
    [SerializeField] private float edgeDamageFraction = 0.3f;
    [Tooltip("Impulse given to rigidbodies in range (stronger near the centre).")]
    [SerializeField] private float force = 10f;
    [SerializeField] private float upwardsModifier = 0.5f;
    [Tooltip("Other explosive barrels in range go off after this delay.")]
    [SerializeField] private float chainDelay = 0.1f;
    [SerializeField] private LayerMask affectedLayers = ~0;
    [SerializeField] private ExplosionEffect effectPrefab;
    [Tooltip("Explosion effects created up front so the first explosions don't hitch.")]
    [SerializeField] private int prewarmEffects = 4;

    public event Action<ExplosiveBarrel> Exploded;
    public static event Action<ExplosiveBarrel> AnyExploded;

    private Throwable throwable;
    private EffectPool effects;
    private bool exploded;
    private readonly Collider[] hits = new Collider[64];
    private readonly HashSet<IDamageable> damaged = new();
    private readonly HashSet<Rigidbody> pushed = new();

    private void Awake()
    {
        throwable = GetComponent<Throwable>();
        effects = FindAnyObjectByType<EffectPool>();
    }

    private void Start()
    {
        if (effects != null) effects.Prewarm(effectPrefab, prewarmEffects);
    }

    private void OnEnable()
    {
        exploded = false;
        throwable.Impacted += OnImpacted;
    }

    private void OnDisable() => throwable.Impacted -= OnImpacted;

    private void OnImpacted(Throwable t, Collision collision, float impactSpeed)
    {
        if (impactSpeed >= triggerSpeed) Explode();
    }

    public void ExplodeAfter(float delay)
    {
        if (!exploded && isActiveAndEnabled) StartCoroutine(ExplodeLater(delay));
    }

    private IEnumerator ExplodeLater(float delay)
    {
        yield return new WaitForSeconds(delay);
        Explode();
    }

    public void Explode()
    {
        if (exploded) return;
        exploded = true;

        Vector3 center = transform.position;
        int count = Physics.OverlapSphereNonAlloc(center, radius, hits, affectedLayers, QueryTriggerInteraction.Ignore);
        damaged.Clear();
        pushed.Clear();

        for (int i = 0; i < count; i++)
        {
            Collider col = hits[i];
            if (col.transform.IsChildOf(transform)) continue;

            float distance = Vector3.Distance(center, col.bounds.ClosestPoint(center));
            float damage = maxDamage * Mathf.Lerp(1f, edgeDamageFraction, Mathf.Clamp01(distance / radius));

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target != null && target.IsAlive && damaged.Add(target))
                target.TakeDamage(damage, gameObject);

            Rigidbody rb = col.attachedRigidbody;
            if (rb == null || !pushed.Add(rb)) continue;
            if (!rb.isKinematic) rb.AddExplosionForce(force, center, radius, upwardsModifier, ForceMode.Impulse);
            if (rb.TryGetComponent(out ExplosiveBarrel other) && other != this) other.ExplodeAfter(chainDelay);
        }

        if (effects != null && effectPrefab != null) effects.Play(effectPrefab, center, radius);

        Exploded?.Invoke(this);
        AnyExploded?.Invoke(this);
        gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
