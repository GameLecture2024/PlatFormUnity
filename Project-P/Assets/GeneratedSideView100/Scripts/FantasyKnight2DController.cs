using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public class FantasyKnight2DController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5.5f;
    [SerializeField] private float speedDampTime = 0.08f;

    [Header("Input Actions (New Input System)")]
    [SerializeField] private InputAction moveAction;
    [SerializeField] private InputAction attackAction;

    private Animator animator;
    private float currentMoveInput;
    private float facingDirection = 1f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        animator = GetComponent<Animator>();
        SetupDefaultInputActions();
    }

    private void SetupDefaultInputActions()
    {
        if (moveAction == null || moveAction.bindings.Count == 0)
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
        }

        if (attackAction == null || attackAction.bindings.Count == 0)
        {
            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/f");
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Mouse>/leftButton");
        }
    }

    private void OnEnable()
    {
        if (moveAction != null)
        {
            moveAction.performed += OnMovePerformed;
            moveAction.canceled += OnMoveCanceled;
            moveAction.Enable();
        }

        if (attackAction != null)
        {
            attackAction.performed += OnAttackPerformed;
            attackAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (moveAction != null)
        {
            moveAction.performed -= OnMovePerformed;
            moveAction.canceled -= OnMoveCanceled;
            moveAction.Disable();
        }

        if (attackAction != null)
        {
            attackAction.performed -= OnAttackPerformed;
            attackAction.Disable();
        }
    }

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        currentMoveInput = context.ReadValue<float>();
    }

    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        currentMoveInput = 0f;
    }

    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }
    }

    private void Update()
    {
        float absSpeed = Mathf.Abs(currentMoveInput);

        if (absSpeed > 0.01f)
        {
            facingDirection = Mathf.Sign(currentMoveInput);
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facingDirection;
            transform.localScale = scale;

            transform.position += Vector3.right * (currentMoveInput * moveSpeed * Time.deltaTime);
        }

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, absSpeed, speedDampTime, Time.deltaTime);
        }
    }
}
