using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// References:
//   SphereCastAll:      https://docs.unity3d.com/ScriptReference/Physics.SphereCastAll.html
//   Vector3.Dot:        https://docs.unity3d.com/ScriptReference/Vector3.Dot.html
//   Rigidbody velocity: https://docs.unity3d.com/ScriptReference/Rigidbody-linearVelocity.html
//   Input System actions: https://docs.unity3d.com/Packages/com.unity.inputsystem@latest
public class TelekinesisController : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Player/Grab (right mouse): grab or drop.")]
    [SerializeField] private InputActionReference grabAction;
    [Tooltip("Player/Attack (left mouse): throw.")]
    [SerializeField] private InputActionReference throwAction;

    [Header("References")]
    [Tooltip("Leave empty to use Camera.main.")]
    [SerializeField] private Transform cameraTransform;

    [Header("Grabbing")]
    [Tooltip("Measured from the camera, which sits a few metres behind the player.")]
    [SerializeField] private float grabRange = 15f;
    [Tooltip("Thickness of the aim ray, so you don't have to aim pixel-perfectly.")]
    [SerializeField] private float grabRadius = 0.4f;
    [SerializeField] private LayerMask grabMask = ~0;

    [Header("Holding")]
    [Tooltip("How far past the player (along the camera's view) the object floats.")]
    [SerializeField] private float holdAhead = 1.5f;
    [Tooltip("Lowest the hold point may go, above the player's pivot (when looking down).")]
    [SerializeField] private float minHoldHeight = 0f;
    [Tooltip("How quickly the held object catches up with the hold point.")]
    [SerializeField] private float followStrength = 15f;
    [SerializeField] private float maxHoldSpeed = 20f;
    [Tooltip("If the object gets stuck this far from the hold point (e.g. behind a wall), drop it.")]
    [SerializeField] private float breakDistance = 6f;

    [Header("Throwing")]
    [SerializeField] private float throwPower = 30f;
    [Tooltip("Player and object ignore each other this long after a throw, so it can't hit you on the way out.")]
    [SerializeField] private float restoreCollisionDelay = 0.25f;

    public Throwable Held { get; private set; }

    public event Action<Throwable> Grabbed;
    public event Action<Throwable> Thrown;
    public event Action<Throwable> Dropped;

    private Collider[] ownColliders;

    private Vector3 HoldPoint
    {
        get
        {
            Vector3 camPos = cameraTransform.position;
            Vector3 camFwd = cameraTransform.forward;
            float playerDepth = Vector3.Dot(transform.position - camPos, camFwd);
            Vector3 p = camPos + camFwd * (playerDepth + holdAhead);
            p.y = Mathf.Max(p.y, transform.position.y + minHoldHeight);
            return p;
        }
    }

    private void Awake()
    {
        ownColliders = GetComponentsInChildren<Collider>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void OnEnable()
    {
        grabAction.action.performed += OnGrabPressed;
        throwAction.action.performed += OnThrowPressed;
        grabAction.action.Enable();
        throwAction.action.Enable();
    }

    private void OnDisable()
    {
        grabAction.action.performed -= OnGrabPressed;
        throwAction.action.performed -= OnThrowPressed;
        grabAction.action.Disable();
        throwAction.action.Disable();
        if (Held) Drop();
    }

    private void OnGrabPressed(InputAction.CallbackContext _)
    {
        if (Held) Drop();
        else TryGrab();
    }

    private void OnThrowPressed(InputAction.CallbackContext _)
    {
        if (Held) Throw();
    }

    public Throwable FindGrabTarget()
    {
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        RaycastHit[] hits = Physics.SphereCastAll(ray, grabRadius, grabRange, grabMask, QueryTriggerInteraction.Ignore);

        Throwable best = null;
        float bestDistance = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (IsOwnCollider(hit.collider) || hit.rigidbody == null) continue;
            if (!hit.rigidbody.TryGetComponent(out Throwable t)) continue;
            if (t.CurrentState == Throwable.State.Held) continue;
            if (hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                best = t;
            }
        }
        return best;
    }

    private void TryGrab()
    {
        Throwable target = FindGrabTarget();
        if (target == null) return;

        Held = target;
        Held.IgnoreCollisionsWith(ownColliders, true);
        Held.OnGrabbed(gameObject);
        Grabbed?.Invoke(Held);
    }

    private void Drop()
    {
        Throwable t = Held;
        Release();
        t.OnDropped();
        Dropped?.Invoke(t);
    }

    private void Throw()
    {
        Throwable t = Held;
        Release();

        Vector3 direction = (t.Body.position - cameraTransform.position).normalized;
        float speed = throwPower / Mathf.Sqrt(t.Body.mass);
        t.OnThrown(direction * speed);
        Thrown?.Invoke(t);
    }

    private void Release()
    {
        Throwable t = Held;
        Held = null;
        StartCoroutine(RestoreCollisionsLater(t));
    }

    private IEnumerator RestoreCollisionsLater(Throwable t)
    {
        yield return new WaitForSeconds(restoreCollisionDelay);
        if (t && t != Held) t.IgnoreCollisionsWith(ownColliders, false);
    }

    private bool IsOwnCollider(Collider c) => c.transform.IsChildOf(transform);

    private void FixedUpdate()
    {
        if (Held == null) return;

        if (!Held.isActiveAndEnabled || Held.CurrentState != Throwable.State.Held)
        {
            Held = null;
            return;
        }

        Rigidbody rb = Held.Body;
        Vector3 toTarget = HoldPoint - rb.position;

        if (toTarget.magnitude > breakDistance)
        {
            Drop();
            return;
        }

        rb.linearVelocity = Vector3.ClampMagnitude(toTarget * followStrength, maxHoldSpeed);
        rb.angularVelocity *= 0.9f;
    }

    private void OnDrawGizmosSelected()
    {
        if (cameraTransform == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(HoldPoint, 0.25f);
    }
}
