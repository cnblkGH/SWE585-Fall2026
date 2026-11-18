using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float backwardSpeedMultiplier = 0.6f;
    public float turnSpeed = 140f;
    public bool canMove = true;

    [Header("Ball (Space: latch, Space again: push)")]
    public float pushSpeed = 30f;
    public float contactTolerance = 0.25f;
    public float holdGap = 0.2f;
    public float maxCarrySpeed = 30f;
    public float maxHoldLag = 3f;

    Rigidbody rb;
    CapsuleCollider capsule;
    Rigidbody keyBody;
    Collider keyCollider;
    float keyRadius;
    float holdDistance;
    float holdHeight;
    PhysicsMaterial slipperyMaterial;
    PhysicsMaterial keyOriginalMaterial;
    bool holding;
    float moveInput;
    float turnInput;
    bool actionRequested;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    void Start()
    {
        KeyItem key = FindFirstObjectByType<KeyItem>();
        if (key == null) return;

        keyBody = key.GetComponent<Rigidbody>();
        keyCollider = key.GetComponent<Collider>();

        SphereCollider sphere = key.GetComponent<SphereCollider>();
        if (sphere != null)
        {
            Vector3 s = key.transform.lossyScale;
            keyRadius = sphere.radius * Mathf.Max(s.x, Mathf.Max(s.y, s.z));
        }
        keyRadius = Mathf.Max(keyRadius, 0.01f);
        holdDistance = capsule.radius + keyRadius + holdGap;
    }

    void Update()
    {
        ReadInput();
    }

    void ReadInput()
    {
        if (!canMove)
        {
            moveInput = 0f;
            turnInput = 0f;
            actionRequested = false;
            return;
        }

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null)
        {
            moveInput = 0f;
            turnInput = 0f;
            return;
        }
        moveInput = ((kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f)
                  - ((kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f);
        turnInput = ((kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f)
                  - ((kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f);
        if (kb.spaceKey.wasPressedThisFrame) actionRequested = true;
#else
        moveInput = Input.GetAxisRaw("Vertical");
        turnInput = Input.GetAxisRaw("Horizontal");
        if (Input.GetKeyDown(KeyCode.Space)) actionRequested = true;
#endif
    }

    void FixedUpdate()
    {
        Quaternion rot = rb.rotation * Quaternion.Euler(0f, turnInput * turnSpeed * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rot);

        float speed = moveInput >= 0f ? moveSpeed : moveSpeed * backwardSpeedMultiplier;
        Vector3 forward = rot * Vector3.forward;
        Vector3 planar = forward * (moveInput * speed);
        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(planar.x, v.y, planar.z);
        rb.angularVelocity = Vector3.zero;

        if (actionRequested)
        {
            actionRequested = false;
            if (holding) PushKey(forward);
            else if (TouchingKey()) LatchKey();
        }

        if (holding) CarryKey(forward, planar);
    }

    bool TouchingKey()
    {
        if (keyBody == null) return false;

        Vector3 offset = keyBody.position - rb.position;
        offset.y = 0f;
        return offset.magnitude <= capsule.radius + keyRadius + contactTolerance;
    }

    void LatchKey()
    {
        holding = true;
        holdHeight = keyBody.position.y;
        if (keyCollider != null)
        {
            Physics.IgnoreCollision(capsule, keyCollider, true);
            keyOriginalMaterial = keyCollider.sharedMaterial;
            keyCollider.sharedMaterial = GetSlipperyMaterial();
        }
        keyBody.WakeUp();
    }

    void CarryKey(Vector3 forward, Vector3 planar)
    {
        Vector3 anchor = rb.position + new Vector3(planar.x, 0f, planar.z) * Time.fixedDeltaTime + forward * holdDistance;
        Vector3 toAnchor = anchor - keyBody.position;
        toAnchor.y = 0f;

        if (toAnchor.magnitude > maxHoldLag)
        {
            DropKey();
            return;
        }

        Vector3 velocity = toAnchor / Time.fixedDeltaTime;
        if (velocity.magnitude > maxCarrySpeed) velocity = velocity.normalized * maxCarrySpeed;

        Vector3 current = keyBody.linearVelocity;
        keyBody.linearVelocity = new Vector3(velocity.x, Mathf.Min(current.y, 0f), velocity.z);
        keyBody.angularVelocity = Vector3.zero;

        Vector3 p = keyBody.position;
        if (p.y > holdHeight + 0.03f)
        {
            keyBody.position = new Vector3(p.x, holdHeight, p.z);
        }
    }

    void PushKey(Vector3 forward)
    {
        DropKey();

        Vector3 current = keyBody.linearVelocity;
        keyBody.linearVelocity = new Vector3(forward.x * pushSpeed, Mathf.Min(current.y, 0f), forward.z * pushSpeed);
        keyBody.angularVelocity = Vector3.zero;
        keyBody.WakeUp();
    }

    void DropKey()
    {
        holding = false;
        if (keyCollider == null) return;

        Physics.IgnoreCollision(capsule, keyCollider, false);
        keyCollider.sharedMaterial = keyOriginalMaterial;
    }

    PhysicsMaterial GetSlipperyMaterial()
    {
        if (slipperyMaterial == null)
        {
            slipperyMaterial = new PhysicsMaterial("HeldBall")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
        }
        return slipperyMaterial;
    }
}
