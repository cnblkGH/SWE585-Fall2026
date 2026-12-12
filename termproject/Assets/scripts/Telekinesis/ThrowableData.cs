using UnityEngine;

// Reference: https://docs.unity3d.com/Manual/class-ScriptableObject.html
[CreateAssetMenu(fileName = "ThrowableData", menuName = "Telekinetic Arena/Throwable Data")]
public class ThrowableData : ScriptableObject
{
    [Tooltip("Copied into the Rigidbody's mass on Awake.")]
    [Min(0.1f)] public float mass = 2f;

    [Tooltip("Damage = mass x impact speed x this.")]
    [Min(0f)] public float damageMultiplier = 0.5f;

    [Tooltip("Impacts slower than this (m/s) deal no damage, so slow bumps are harmless.")]
    [Min(0f)] public float minDamageSpeed = 4f;
}
