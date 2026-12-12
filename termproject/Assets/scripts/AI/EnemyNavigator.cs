using UnityEngine;
using UnityEngine.AI;

// References:
//   NavMesh.CalculatePath:     https://docs.unity3d.com/ScriptReference/AI.NavMesh.CalculatePath.html
//   NavMeshPath.GetCornersNonAlloc: https://docs.unity3d.com/ScriptReference/AI.NavMeshPath.GetCornersNonAlloc.html
//   NavMesh.SamplePosition:    https://docs.unity3d.com/ScriptReference/AI.NavMesh.SamplePosition.html
//   ForceMode.Acceleration:    https://docs.unity3d.com/ScriptReference/ForceMode.Acceleration.html
[RequireComponent(typeof(Rigidbody))]
public class EnemyNavigator : MonoBehaviour
{
    [SerializeField] private float repathInterval = 0.4f;
    [Tooltip("Counts a corner as reached within this distance, then heads for the next one.")]
    [SerializeField] private float cornerReachDistance = 0.6f;
    [Tooltip("How far from the NavMesh a position may be and still be snapped onto it.")]
    [SerializeField] private float sampleDistance = 2f;
    [Tooltip("Below this speed (m/s) while trying to move counts as stuck.")]
    [SerializeField] private float stuckSpeed = 0.3f;
    [SerializeField] private float stuckTime = 0.5f;
    [Tooltip("How long to sidestep after getting stuck.")]
    [SerializeField] private float unstickTime = 0.4f;

    public Vector3 DesiredDirection { get; private set; }

    public float RepathInterval
    {
        get => repathInterval;
        set => repathInterval = Mathf.Max(0.02f, value);
    }

    private Rigidbody body;
    private NavMeshPath path;
    private readonly Vector3[] corners = new Vector3[32];
    private int cornerCount;
    private int cornerIndex;
    private float repathTimer;
    private float stuckTimer;
    private float unstickTimer;
    private Vector3 unstickDirection;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        path = new NavMeshPath();
    }

    private void OnEnable()
    {
        cornerCount = 0;
        repathTimer = Random.Range(0f, repathInterval);
        stuckTimer = 0f;
        unstickTimer = 0f;
    }

    public void MoveTowards(Vector3 destination, float maxSpeed, float maxAcceleration, float dt)
    {
        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            Repath(destination);
        }

        if (unstickTimer > 0f)
        {
            unstickTimer -= dt;
            DesiredDirection = unstickDirection;
            Steer(unstickDirection * maxSpeed, maxAcceleration);
            return;
        }

        Vector3 toNext = NextCorner(destination) - body.position;
        toNext.y = 0f;
        DesiredDirection = toNext.sqrMagnitude > 0.0001f ? toNext.normalized : Vector3.zero;
        Steer(DesiredDirection * maxSpeed, maxAcceleration);

        Vector3 velocity = body.linearVelocity;
        velocity.y = 0f;
        if (DesiredDirection != Vector3.zero && velocity.magnitude < stuckSpeed)
        {
            stuckTimer += dt;
            if (stuckTimer >= stuckTime)
            {
                stuckTimer = 0f;
                Repath(destination);
                repathTimer = repathInterval;
                float side = Random.value < 0.5f ? -1f : 1f;
                unstickDirection = Vector3.Cross(Vector3.up, DesiredDirection) * side;
                unstickTimer = unstickTime;
            }
        }
        else
        {
            stuckTimer = 0f;
        }
    }

    public void Brake(float maxAcceleration)
    {
        DesiredDirection = Vector3.zero;
        Steer(Vector3.zero, maxAcceleration);
    }

    private void Steer(Vector3 desiredVelocity, float maxAcceleration)
    {
        Vector3 velocity = body.linearVelocity;
        velocity.y = 0f;
        Vector3 needed = (desiredVelocity - velocity) / Time.fixedDeltaTime;
        body.AddForce(Vector3.ClampMagnitude(needed, maxAcceleration), ForceMode.Acceleration);
    }

    private void Repath(Vector3 destination)
    {
        bool ok =
            NavMesh.SamplePosition(body.position, out NavMeshHit from, sampleDistance, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(destination, out NavMeshHit to, sampleDistance, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) &&
            path.status != NavMeshPathStatus.PathInvalid;

        if (ok)
        {
            cornerCount = path.GetCornersNonAlloc(corners);
            cornerIndex = cornerCount > 1 ? 1 : 0;
        }
        else
        {
            cornerCount = 0;
        }
    }

    private Vector3 NextCorner(Vector3 destination)
    {
        if (cornerCount == 0) return destination;

        while (cornerIndex < cornerCount - 1 && FlatDistance(body.position, corners[cornerIndex]) < cornerReachDistance)
            cornerIndex++;

        return cornerIndex >= cornerCount - 1 ? destination : corners[cornerIndex];
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i + 1 < cornerCount; i++)
            Gizmos.DrawLine(corners[i], corners[i + 1]);
    }
}
