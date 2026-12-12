using System;
using UnityEngine;

public enum Sfx
{
    Grab, Drop, Throw, HoldLoop,
    ImpactLight, ImpactHeavy,
    EnemyHit, EnemyDeath, PlayerHurt, PlayerDeath,
    Explosion, RusherAttack, ThrowerThrow,
    WaveStart, GameOver, Victory
}

// References:
//   ScriptableObject: https://docs.unity3d.com/Manual/class-ScriptableObject.html
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Telekinetic Arena/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Sfx id;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        public Vector2 pitchRange = new Vector2(0.95f, 1.05f);
        [Tooltip("0 = heard the same everywhere (UI, player), 1 = positioned in the world.")]
        [Range(0f, 1f)] public float spatialBlend = 1f;
    }

    public Entry[] entries = Array.Empty<Entry>();

    public Entry Get(Sfx id)
    {
        foreach (Entry e in entries)
            if (e.id == id) return e;
        return null;
    }
}
