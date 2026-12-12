using UnityEngine;

[CreateAssetMenu(fileName = "EnemyData", menuName = "Telekinetic Arena/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Movement")]
    [Tooltip("Top speed while chasing (m/s).")]
    [Min(0f)] public float moveSpeed = 5f;
    [Tooltip("Max steering acceleration (m/s^2). Lower = more drift around corners.")]
    [Min(0f)] public float acceleration = 25f;
    [Tooltip("Degrees per second the enemy can turn.")]
    [Min(0f)] public float turnSpeed = 540f;

    [Header("Attack")]
    [Tooltip("Starts attacking when the player is this close (centre to centre, metres).")]
    [Min(0f)] public float attackRange = 1.8f;
    [Tooltip("Extra reach when the hit lands; if the player has moved further than range + this, it misses.")]
    [Min(0f)] public float attackReachBonus = 0.5f;
    [Min(0f)] public float attackDamage = 10f;
    [Tooltip("Delay between starting an attack and the hit (gives the player time to get away).")]
    [Min(0f)] public float attackWindup = 0.4f;
    [Tooltip("Pause after the hit before chasing or attacking again.")]
    [Min(0f)] public float attackCooldown = 0.8f;

    [Header("Score")]
    [Min(0)] public int scoreValue = 100;

    [Header("Reactions")]
    [Tooltip("A single hit at least this strong staggers the enemy.")]
    [Min(0f)] public float staggerDamageThreshold = 10f;
    [Tooltip("Seconds the enemy is helpless (no steering) after being staggered.")]
    [Min(0f)] public float staggerDuration = 0.8f;
    [Tooltip("Seconds the body stays after death before it is removed.")]
    [Min(0f)] public float corpseTime = 2f;
}
