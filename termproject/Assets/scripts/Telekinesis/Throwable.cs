using System;
using System.Collections.Generic;
using UnityEngine;

// References:
//   CCD:               https://docs.unity3d.com/Manual/ContinuousCollisionDetection.html
//   Collision speed:   https://docs.unity3d.com/ScriptReference/Collision-relativeVelocity.html
//   IgnoreCollision:   https://docs.unity3d.com/ScriptReference/Physics.IgnoreCollision.html
[RequireComponent(typeof(Rigidbody))]
public class Throwable : MonoBehaviour
{
    public enum State { Idle, Held, Thrown }

    [SerializeField] private ThrowableData data;

    [Header("Landing")]
    [Tooltip("A thrown object slower than this (m/s)...")]
    [SerializeField] private float settleSpeed = 1f;
    [Tooltip("...for this many seconds counts as landed and goes back to Idle.")]
    [SerializeField] private float settleTime = 0.3f;

    public State CurrentState { get; private set; } = State.Idle;
    public Rigidbody Body { get; private set; }
    public ThrowableData Data => data;

    public event Action<Throwable, Collision, float> Impacted;
    public static event Action<Throwable, Collision, float> AnyImpacted;

    private Collider[] colliders;
    private GameObject thrower;
    private float slowTimer;
    private readonly HashSet<IDamageable> hitThisThrow = new();

    private float DamageMultiplier => data ? data.damageMultiplier : 0.5f;
    private float MinDamageSpeed => data ? data.minDamageSpeed : 4f;

    private void Awake()
    {
        Body = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        if (data) Body.mass = data.mass;
    }

    public void OnGrabbed(GameObject by)
    {
        thrower = by;
        CurrentState = State.Held;
        Body.useGravity = false;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public void OnDropped()
    {
        Body.useGravity = true;
        SetIdle();
    }

    public void OnThrown(Vector3 velocity, GameObject by = null)
    {
        if (by != null) thrower = by;
        Body.useGravity = true;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.angularVelocity = Vector3.zero;
        Body.linearVelocity = velocity;
        hitThisThrow.Clear();
        slowTimer = 0f;
        CurrentState = State.Thrown;
    }

    public void ResetToIdle()
    {
        Body.useGravity = true;
        SetIdle();
    }

    public void IgnoreCollisionsWith(Collider[] others, bool ignore)
    {
        foreach (Collider mine in colliders)
            foreach (Collider other in others)
                if (mine && other) Physics.IgnoreCollision(mine, other, ignore);
    }

    private void FixedUpdate()
    {
        if (CurrentState != State.Thrown) return;

        if (Body.linearVelocity.magnitude < settleSpeed)
        {
            slowTimer += Time.fixedDeltaTime;
            if (slowTimer >= settleTime) SetIdle();
        }
        else
        {
            slowTimer = 0f;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (CurrentState != State.Thrown) return;

        float impactSpeed = collision.relativeVelocity.magnitude;
        Impacted?.Invoke(this, collision, impactSpeed);
        AnyImpacted?.Invoke(this, collision, impactSpeed);

        if (impactSpeed < MinDamageSpeed) return;
        if (thrower && collision.collider.transform.IsChildOf(thrower.transform)) return;

        IDamageable target = collision.collider.GetComponentInParent<IDamageable>();
        if (target == null || !target.IsAlive) return;
        if (!hitThisThrow.Add(target)) return;

        float damage = Body.mass * impactSpeed * DamageMultiplier;
        target.TakeDamage(damage, gameObject);
    }

    private void SetIdle()
    {
        CurrentState = State.Idle;
        thrower = null;
        slowTimer = 0f;
        Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        Body.interpolation = RigidbodyInterpolation.None;
    }
}
