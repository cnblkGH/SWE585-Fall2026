using UnityEngine;

// Marks the arena pit: place this at the pit's centre on the floor and set the radius so the
// cyan circle runs just inside the pit wall. Telekinetic Arena > Prepare Arena then limits the
// NavMesh to the pit and builds an invisible wall ring at this radius.
public class PitBounds : MonoBehaviour
{
    [Min(1f)] public float radius = 15f;
    [Min(1f)] public float wallHeight = 6f;
    [Min(8)] public int wallSegments = 48;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        const int steps = 64;
        Vector3 c = transform.position;
        Vector3 previous = c + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= steps; i++)
        {
            float a = i * Mathf.PI * 2f / steps;
            Vector3 next = c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(previous, next);
            Gizmos.DrawLine(previous + Vector3.up * wallHeight, next + Vector3.up * wallHeight);
            previous = next;
        }
    }
}
