using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Offset (behind and above the target)")]
    public float distance = 8f;
    public float height = 4.5f;
    public float lookHeight = 1.9f;

    [Header("Smoothing (higher = snappier)")]
    public float positionSmoothing = 8f;
    public float rotationSmoothing = 6f;

    [Header("Wall avoidance")]
    public LayerMask obstacleMask = ~0;
    public float obstacleCheckHeight = 1f;
    public float wallMargin = 0.35f;
    public float minDistance = 0.1f;

    float yaw;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Start()
    {
        Snap();
    }

    public void Snap()
    {
        if (target == null) return;
        yaw = target.eulerAngles.y;
        transform.position = KeepInLineOfSight(DesiredPosition());
        transform.rotation = DesiredRotation();
    }

    void LateUpdate()
    {
        if (target == null) return;

        yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 1f - Mathf.Exp(-rotationSmoothing * Time.deltaTime));

        Vector3 desired = KeepInLineOfSight(DesiredPosition());
        Vector3 smoothed = Vector3.Lerp(transform.position, desired,
            1f - Mathf.Exp(-positionSmoothing * Time.deltaTime));

        transform.position = KeepInLineOfSight(smoothed);
        transform.rotation = DesiredRotation();
    }

    Vector3 KeepInLineOfSight(Vector3 position)
    {
        Vector3 origin = target.position + Vector3.up * obstacleCheckHeight;
        Vector3 flat = new Vector3(position.x, origin.y, position.z);
        Vector3 toCamera = flat - origin;
        float dist = toCamera.magnitude;
        if (dist < 0.001f) return position;

        Vector3 dir = toCamera / dist;
        int count = Physics.RaycastNonAlloc(origin, dir, hits, dist + wallMargin, obstacleMask,
            QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider.attachedRigidbody != null) continue;
            if (hits[i].distance < nearest) nearest = hits[i].distance;
        }

        if (nearest == float.MaxValue) return position;

        float allowed = Mathf.Clamp(nearest - wallMargin, minDistance, dist);
        return new Vector3(origin.x + dir.x * allowed, position.y, origin.z + dir.z * allowed);
    }

    Vector3 DesiredPosition()
    {
        return target.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -distance);
    }

    Quaternion DesiredRotation()
    {
        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        return Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
    }
}
