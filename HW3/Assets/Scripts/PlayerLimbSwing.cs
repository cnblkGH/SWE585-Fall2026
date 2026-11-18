using UnityEngine;

public class PlayerLimbSwing : MonoBehaviour
{
    public Rigidbody body;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;

    public float maxSwingAngle = 40f;
    public float cadence = 2f;
    public float referenceSpeed = 5f;

    float phase;
    float amplitude;
    Vector3 lastPosition;

    void Awake()
    {
        if (body == null) body = GetComponentInParent<Rigidbody>();
        lastPosition = transform.position;
    }

    void Update()
    {
        float speed = CurrentSpeed();

        float targetAmplitude = Mathf.Clamp01(speed / referenceSpeed) * maxSwingAngle;
        amplitude = Mathf.MoveTowards(amplitude, targetAmplitude, 360f * Time.deltaTime);
        phase += speed * cadence * Time.deltaTime;

        float a = Mathf.Sin(phase) * amplitude;
        Apply(leftLeg, a);
        Apply(rightLeg, -a);
        Apply(leftArm, -a);
        Apply(rightArm, a);
    }

    float CurrentSpeed()
    {
        Vector3 position = transform.position;
        float dt = Time.deltaTime;
        Vector3 v = Vector3.zero;

        if (body != null && !body.isKinematic)
        {
            v = body.linearVelocity;
        }
        else if (dt > 0f)
        {
            v = (position - lastPosition) / dt;
        }

        lastPosition = position;
        return new Vector3(v.x, 0f, v.z).magnitude;
    }

    static void Apply(Transform t, float angle)
    {
        if (t != null) t.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }
}
