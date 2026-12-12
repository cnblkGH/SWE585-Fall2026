using System;
using UnityEngine;

// Reference: https://learn.microsoft.com/dotnet/csharp/programming-guide/events/
public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    [Tooltip("Deactivate the GameObject at 0 HP (later the pool will take it back instead).")]
    [SerializeField] private bool disableOnDeath = true;
    [SerializeField] private bool logDamage = true;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public bool IsAlive => Current > 0f;
    public bool Invulnerable { get; set; }

    public event Action<float, float> Damaged;
    public event Action Died;
    public static event Action<Health, float> AnyDamaged;
    public static event Action<Health> AnyDied;

    private void OnEnable() => Current = maxHealth;

    public void TakeDamage(float amount, GameObject source)
    {
        if (!IsAlive || amount <= 0f || Invulnerable) return;

        Current = Mathf.Max(0f, Current - amount);

        if (logDamage)
            Debug.Log($"{name} took {amount:F1} damage from {(source ? source.name : "?")} " +
                      $"({Current:F0}/{maxHealth:F0})", this);

        Damaged?.Invoke(amount, Current);
        AnyDamaged?.Invoke(this, amount);

        if (Current <= 0f)
        {
            Died?.Invoke();
            AnyDied?.Invoke(this);
            if (disableOnDeath) gameObject.SetActive(false);
        }
    }
}
