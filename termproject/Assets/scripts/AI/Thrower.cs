using UnityEngine;

// References:
//   Projectile motion (constant acceleration): https://en.wikipedia.org/wiki/Projectile_motion
//   Physics.gravity: https://docs.unity3d.com/ScriptReference/Physics-gravity.html
public class Thrower : Enemy
{
    [Header("Throwing")]
    [SerializeField] private float releaseHeight = 1f;
    [SerializeField] private float releaseForward = 0.9f;
    [Tooltip("Used to pick the flight time: distance / speed, clamped below.")]
    [SerializeField] private float projectileSpeed = 12f;
    [SerializeField] private float minFlightTime = 0.6f;
    [SerializeField] private float maxFlightTime = 1.4f;

    private ProjectilePool pool;

    protected override void Awake()
    {
        base.Awake();
        pool = FindAnyObjectByType<ProjectilePool>();
        if (pool == null) Debug.LogWarning($"{name}: no ProjectilePool in the scene, Thrower can't attack.", this);
    }

    public override void PerformAttack()
    {
        if (!HasLiveTarget || pool == null) return;

        Vector3 start = Body.position + Vector3.up * releaseHeight + transform.forward * releaseForward;
        Vector3 end = Target.position;

        float flightTime = Mathf.Clamp(Vector3.Distance(start, end) / projectileSpeed, minFlightTime, maxFlightTime);
        Vector3 velocity = (end - start) / flightTime - 0.5f * flightTime * Physics.gravity;

        pool.Launch(start, velocity, gameObject);
    }
}
