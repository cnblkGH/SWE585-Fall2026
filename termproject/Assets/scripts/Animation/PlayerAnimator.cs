using UnityEngine;

// References:
//   Animator.SetFloat (with damping): https://docs.unity3d.com/ScriptReference/Animator.SetFloat.html
//   Animator.StringToHash:            https://docs.unity3d.com/ScriptReference/Animator.StringToHash.html
//   Animator.SetLayerWeight:          https://docs.unity3d.com/ScriptReference/Animator.SetLayerWeight.html
//   CharacterController.velocity:     https://docs.unity3d.com/ScriptReference/CharacterController-velocity.html
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private CharacterController controller;
    [SerializeField] private TelekinesisController telekinesis;
    [SerializeField] private Health health;
    [Tooltip("Should match PlayerMovement's Move Speed, so full speed = 1 in the blend tree.")]
    [SerializeField] private float maxSpeed = 6f;
    [SerializeField] private float dampTime = 0.1f;
    [SerializeField] private string upperBodyLayer = "UpperBody";

    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");
    private static readonly int Holding = Animator.StringToHash("Holding");
    private static readonly int Throw = Animator.StringToHash("Throw");
    private static readonly int Dead = Animator.StringToHash("Dead");

    private int upperLayerIndex = -1;

    private void Awake()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (animator != null) upperLayerIndex = animator.GetLayerIndex(upperBodyLayer);
    }

    private void OnEnable()
    {
        if (telekinesis != null)
        {
            telekinesis.Grabbed += OnGrabbed;
            telekinesis.Thrown += OnThrown;
            telekinesis.Dropped += OnDropped;
        }
        if (health != null) health.Died += OnDied;
    }

    private void OnDisable()
    {
        if (telekinesis != null)
        {
            telekinesis.Grabbed -= OnGrabbed;
            telekinesis.Thrown -= OnThrown;
            telekinesis.Dropped -= OnDropped;
        }
        if (health != null) health.Died -= OnDied;
    }

    private void Update()
    {
        if (animator == null || controller == null) return;

        Vector3 velocity = controller.velocity;
        velocity.y = 0f;
        Vector3 local = transform.InverseTransformDirection(velocity) / maxSpeed;

        animator.SetFloat(MoveX, local.x, dampTime, Time.deltaTime);
        animator.SetFloat(MoveY, local.z, dampTime, Time.deltaTime);
    }

    private void OnGrabbed(Throwable t) => animator.SetBool(Holding, true);

    private void OnDropped(Throwable t) => animator.SetBool(Holding, false);

    private void OnThrown(Throwable t)
    {
        animator.SetBool(Holding, false);
        animator.SetTrigger(Throw);
    }

    private void OnDied()
    {
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        if (upperLayerIndex >= 0) animator.SetLayerWeight(upperLayerIndex, 0f);
        animator.SetTrigger(Dead);
    }
}
