using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference moveAction; 

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float turnSmoothTime = 0.1f; 
    [SerializeField] private float gravity = -20f;        

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [Tooltip("While this holds an object, the player faces the camera's aim and strafes.")]
    [SerializeField] private TelekinesisController telekinesis;
    [Tooltip("Keep facing the aim this long after a throw, so the throw animation isn't turned by movement.")]
    [SerializeField] private float aimLingerTime = 0.8f;
    [Tooltip("The player faces the point this far along the camera's centre line (where the crosshair is).")]
    [SerializeField] private float aimDistance = 40f;
    [Tooltip("Extra turn (degrees, + = right) while the throw animation plays, to line the arm swing up with the crosshair.")]
    [SerializeField] private float throwFacingOffset = 0f;   

    private CharacterController controller;
    private float verticalVelocity;
    private float turnSmoothVelocity;
    private float aimTimer; 

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Start()
    {
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    
    private void OnEnable() => moveAction.action.Enable();
    private void OnDisable() => moveAction.action.Disable();

    private void Update()
    {
        Vector2 input = moveAction.action.ReadValue<Vector2>();
        Vector3 moveDir = GetCameraRelativeDirection(input);

        
        if (telekinesis != null && telekinesis.Held != null) aimTimer = aimLingerTime;
        else aimTimer -= Time.deltaTime;
        bool aiming = aimTimer > 0f;

        if (aiming || moveDir.sqrMagnitude > 0.01f)
        {
            bool throwing = aiming && (telekinesis == null || telekinesis.Held == null);
            float targetAngle = aiming
                ? AimYaw() + (throwing ? throwFacingOffset : 0f)
                : Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);
        }

        
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime); 
    }

    
    private float AimYaw()
    {
        Vector3 aimPoint = cameraTransform.position + cameraTransform.forward * aimDistance;
        Vector3 toAim = aimPoint - transform.position;
        toAim.y = 0f;
        return toAim.sqrMagnitude > 0.001f
            ? Mathf.Atan2(toAim.x, toAim.z) * Mathf.Rad2Deg
            : cameraTransform.eulerAngles.y;
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 dir = forward * input.y + right * input.x;
        return Vector3.ClampMagnitude(dir, 1f); 
    }
}