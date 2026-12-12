using System;
using UnityEngine;

// References:
//   ScriptableObject: https://docs.unity3d.com/Manual/class-ScriptableObject.html
//   Serializable:     https://docs.unity3d.com/ScriptReference/Serializable.html
[CreateAssetMenu(fileName = "Wave", menuName = "Telekinetic Arena/Wave Data")]
public class WaveData : ScriptableObject
{
    [Serializable]
    public class SpawnGroup
    {
        public Enemy enemyPrefab;
        [Min(0)] public int count = 3;
    }

    public SpawnGroup[] groups = { new SpawnGroup() };
    [Tooltip("Seconds between two spawns in this wave.")]
    [Min(0f)] public float spawnInterval = 1f;

    public int TotalCount
    {
        get
        {
            int total = 0;
            foreach (SpawnGroup g in groups)
                if (g.enemyPrefab != null) total += g.count;
            return total;
        }
    }
}
