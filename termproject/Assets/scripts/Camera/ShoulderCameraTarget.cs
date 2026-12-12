using UnityEngine;

// References:
//   Cinemachine Orbital Follow: https://docs.unity3d.com/Packages/com.unity.cinemachine@latest (Orbital Follow)
//   Vector3.SmoothDamp:        https://docs.unity3d.com/ScriptReference/Vector3.SmoothDamp.html
//   DefaultExecutionOrder:     https://docs.unity3d.com/ScriptReference/DefaultExecutionOrder.html
[DefaultExecutionOrder(100)]
public class ShoulderCameraTarget : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private TelekinesisController telekinesis;
    [Tooltip("Leave empty to use Camera.main.")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Height above the player's pivot the camera looks at.")]
    [SerializeField] private float height = 0.5f;
    [Tooltip("Sideways offset while holding an object. Positive = right shoulder.")]
    [SerializeField] private float holdingShoulderOffset = 1f;
    [Tooltip("Seconds to slide to the shoulder and back.")]
    [SerializeField] private float shiftTime = 0.15f;
    [Tooltip("Stay on the shoulder this long after a throw or drop, so the camera doesn't swing during the throw animation.")]
    [SerializeField] private float releaseDelay = 0.8f;

    private float currentOffset;
    private float offsetVelocity;
    private float holdTimer;

    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Start() => transform.position = player.position + Vector3.up * height;

    private void Update()
    {
        if (telekinesis != null && telekinesis.Held != null) holdTimer = releaseDelay;
        else holdTimer -= Time.deltaTime;
        float targetOffset = holdTimer > 0f ? holdingShoulderOffset : 0f;
        currentOffset = Mathf.SmoothDamp(currentOffset, targetOffset, ref offsetVelocity, shiftTime);

        Vector3 right = cameraTransform.right;
        right.y = 0f;
        right.Normalize();

        transform.position = player.position + Vector3.up * height + right * currentOffset;
    }
}
