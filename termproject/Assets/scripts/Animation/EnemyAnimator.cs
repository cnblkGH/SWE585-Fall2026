using UnityEngine;

// References:
//   Animator.SetTrigger: https://docs.unity3d.com/ScriptReference/Animator.SetTrigger.html
//   Animator.SetFloat (with damping): https://docs.unity3d.com/ScriptReference/Animator.SetFloat.html
[RequireComponent(typeof(Enemy))]
public class EnemyAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float dampTime = 0.1f;

    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int Hit = Animator.StringToHash("Hit");
    private static readonly int Dead = Animator.StringToHash("Dead");

    private Enemy enemy;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        enemy.ToppleOnDeath = false;
    }

    private void OnEnable() => enemy.StateMachine.StateChanged += OnStateChanged;
    private void OnDisable() => enemy.StateMachine.StateChanged -= OnStateChanged;

    private void Update()
    {
        if (animator == null || enemy.Data == null) return;

        Vector3 velocity = enemy.Body.linearVelocity;
        velocity.y = 0f;
        float normalized = enemy.Data.moveSpeed > 0f ? velocity.magnitude / enemy.Data.moveSpeed : 0f;
        animator.SetFloat(Speed, Mathf.Clamp01(normalized), dampTime, Time.deltaTime);
    }

    private void OnStateChanged(EnemyState from, EnemyState to)
    {
        if (animator == null) return;

        if (to == enemy.Attack) animator.SetTrigger(Attack);
        else if (to == enemy.Staggered) animator.SetTrigger(Hit);
        else if (to == enemy.Dead) animator.SetTrigger(Dead);
        else if (to == enemy.Idle)
        {
            animator.ResetTrigger(Attack);
            animator.ResetTrigger(Hit);
            animator.ResetTrigger(Dead);
        }
    }
}
