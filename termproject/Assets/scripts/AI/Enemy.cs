using System;
using UnityEngine;

// References:
//   Rigidbody.MoveRotation: https://docs.unity3d.com/ScriptReference/Rigidbody.MoveRotation.html
//   RigidbodyConstraints:   https://docs.unity3d.com/ScriptReference/RigidbodyConstraints.html
[RequireComponent(typeof(Rigidbody), typeof(Health), typeof(EnemyNavigator))]
public abstract class Enemy : MonoBehaviour
{
    public const RigidbodyConstraints AliveConstraints =
        RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

    [SerializeField] private EnemyData data;
    [Tooltip("Leave empty to target the Player (the object with PlayerMovement).")]
    [SerializeField] private Transform target;
    [Tooltip("Log every state change to the Console.")]
    [SerializeField] private bool logStateChanges = true;

    public EnemyData Data => data;
    public Rigidbody Body { get; private set; }
    public Health Health { get; private set; }
    public EnemyNavigator Navigator { get; private set; }
    public Transform Target => target;
    public EnemyStateMachine StateMachine { get; } = new EnemyStateMachine();

    public IdleState Idle { get; private set; }
    public ChaseState Chase { get; private set; }
    public AttackState Attack { get; private set; }
    public StaggeredState Staggered { get; private set; }
    public DeadState Dead { get; private set; }

    public event Action<Enemy> Killed;
    public static event Action<Enemy> AnyAttacked;
    public static void NotifyAttacked(Enemy enemy) => AnyAttacked?.Invoke(enemy);
    public event Action<Enemy> Despawned;

    private IDamageable targetHealth;

    public bool HasLiveTarget =>
        target != null && target.gameObject.activeInHierarchy && (targetHealth == null || targetHealth.IsAlive);

    public float DistanceToTarget
    {
        get
        {
            Vector3 d = target.position - Body.position;
            d.y = 0f;
            return d.magnitude;
        }
    }

    public bool ToppleOnDeath { get; set; } = true;

    public bool LogStateChanges
    {
        get => logStateChanges;
        set => logStateChanges = value;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        targetHealth = newTarget != null ? newTarget.GetComponentInParent<IDamageable>() : null;
    }

    public abstract void PerformAttack();

    protected void DamageTarget(float amount) => targetHealth?.TakeDamage(amount, gameObject);

    protected virtual void Awake()
    {
        Body = GetComponent<Rigidbody>();
        Health = GetComponent<Health>();
        Navigator = GetComponent<EnemyNavigator>();

        Body.constraints = AliveConstraints;
        Body.interpolation = RigidbodyInterpolation.Interpolate;

        if (target == null)
        {
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) target = player.transform;
        }
        if (target != null) targetHealth = target.GetComponentInParent<IDamageable>();

        Idle = new IdleState(this);
        Chase = new ChaseState(this);
        Attack = new AttackState(this);
        Staggered = new StaggeredState(this);
        Dead = new DeadState(this);

        StateMachine.StateChanged += (from, to) =>
        {
            if (logStateChanges) Debug.Log($"{name}: {from?.GetType().Name ?? "none"} -> {to.GetType().Name}", this);
        };
    }

    protected virtual void OnEnable()
    {
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Health.Damaged += OnDamaged;
        Health.Died += OnDied;
        StateMachine.ChangeState(Idle);
    }

    protected virtual void OnDisable()
    {
        Health.Damaged -= OnDamaged;
        Health.Died -= OnDied;
    }

    private void Update() => StateMachine.Tick(Time.deltaTime);
    private void FixedUpdate() => StateMachine.FixedTick(Time.fixedDeltaTime);

    private void OnDamaged(float amount, float remaining)
    {
        if (!Health.IsAlive) return;
        if (amount >= data.staggerDamageThreshold) StateMachine.ChangeState(Staggered, reenter: true);
    }

    private void OnDied()
    {
        StateMachine.ChangeState(Dead);
        Killed?.Invoke(this);
    }

    public void Despawn()
    {
        if (Despawned != null) Despawned.Invoke(this);
        else gameObject.SetActive(false);
    }

    public void FaceTowards(Vector3 direction, float dt)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        Quaternion wanted = Quaternion.LookRotation(direction);
        Body.MoveRotation(Quaternion.RotateTowards(Body.rotation, wanted, data.turnSpeed * dt));
    }
}
