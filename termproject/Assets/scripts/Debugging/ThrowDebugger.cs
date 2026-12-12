using System.Collections;
using System.Text;
using UnityEngine;

// References:
//   Animator.bodyRotation: https://docs.unity3d.com/ScriptReference/Animator-bodyRotation.html
//   Debug.DrawRay:         https://docs.unity3d.com/ScriptReference/Debug.DrawRay.html
public class ThrowDebugger : MonoBehaviour
{
    [SerializeField] private float watchSeconds = 1.5f;
    [SerializeField] private float sampleInterval = 0.1f;

    private TelekinesisController telekinesis;
    private Animator animator;
    private Transform cam;

    private void Awake()
    {
        telekinesis = GetComponent<TelekinesisController>();
        animator = GetComponentInChildren<Animator>();
        if (Camera.main != null) cam = Camera.main.transform;
    }

    private void OnEnable() { if (telekinesis != null) telekinesis.Thrown += OnThrown; }
    private void OnDisable() { if (telekinesis != null) telekinesis.Thrown -= OnThrown; }

    private void OnThrown(Throwable t) => StartCoroutine(Watch(t.Body.linearVelocity));

    private IEnumerator Watch(Vector3 throwVelocity)
    {
        float throwYaw = Yaw(throwVelocity);
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"[ThrowDebug] throw direction yaw = {throwYaw:F0}. Angles below are relative to the throw direction (+ = right of it).");
        sb.AppendLine("  time | player obj | model obj | body (pose) | camera");

        for (float time = 0f; time <= watchSeconds; time += sampleInterval)
        {
            float player = Mathf.DeltaAngle(throwYaw, transform.eulerAngles.y);
            float model = animator != null ? Mathf.DeltaAngle(throwYaw, animator.transform.eulerAngles.y) : float.NaN;
            float body = animator != null && animator.isHuman ? Mathf.DeltaAngle(throwYaw, Yaw(animator.bodyRotation * Vector3.forward)) : float.NaN;
            float camera = cam != null ? Mathf.DeltaAngle(throwYaw, Yaw(cam.forward)) : float.NaN;
            sb.AppendLine($"  {time,4:F1} | {player,10:F0} | {model,9:F0} | {body,11:F0} | {camera,6:F0}");

            Vector3 origin = transform.position + Vector3.up;
            Debug.DrawRay(origin, Quaternion.Euler(0f, throwYaw, 0f) * Vector3.forward * 3f, Color.green, 2f);
            Debug.DrawRay(origin, transform.forward * 3f, Color.blue, 2f);
            if (animator != null) Debug.DrawRay(origin, animator.bodyRotation * Vector3.forward * 3f, Color.red, 2f);

            yield return new WaitForSeconds(sampleInterval);
        }
        Debug.Log(sb.ToString(), this);
    }

    private static float Yaw(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude < 1e-6f ? 0f : Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
    }
}
