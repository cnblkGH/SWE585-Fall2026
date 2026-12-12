using UnityEngine;

[RequireComponent(typeof(Throwable))]
public class EnemyProjectile : MonoBehaviour
{
    [Tooltip("Seconds on the ground before it disappears.")]
    [SerializeField] private float lifetimeAfterLanding = 3f;
    [Tooltip("Seconds before it disappears no matter what (unless held).")]
    [SerializeField] private float maxLifetime = 12f;

    public Throwable Item { get; private set; }
    public ProjectilePool Pool { get; set; }

    private float age;
    private float groundedTime;

    private void Awake() => Item = GetComponent<Throwable>();

    private void OnEnable()
    {
        age = 0f;
        groundedTime = 0f;
    }

    private void Update()
    {
        if (Item.CurrentState == Throwable.State.Held)
        {
            age = 0f;
            groundedTime = 0f;
            return;
        }

        age += Time.deltaTime;
        groundedTime = Item.CurrentState == Throwable.State.Idle ? groundedTime + Time.deltaTime : 0f;

        if (groundedTime >= lifetimeAfterLanding || age >= maxLifetime) Despawn();
    }

    private void Despawn()
    {
        if (Pool != null) Pool.Release(this);
        else gameObject.SetActive(false);
    }
}
