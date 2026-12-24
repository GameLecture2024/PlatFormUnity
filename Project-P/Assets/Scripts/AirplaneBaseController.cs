using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public abstract class AirplaneBaseController : MonoBehaviour
{
    [Header("비행기 데이터 에셋 (ScriptableObject)")]
    public AirplaneDataSO airplaneData;

    protected Rigidbody2D rb;
    private InputAction throttleAction;
    private InputAction pitchAction;

    protected bool isThrottlingInput;
    protected float pitchInput;

    protected float currentSpeed;
    protected float currentAngle;
    protected bool isGrounded;
    protected bool isAirborne;

    protected virtual void Awake()
    {
        throttleAction = new InputAction(name: "Throttle", type: InputActionType.Button);
        throttleAction.AddBinding("<Keyboard>/space");

        pitchAction = new InputAction(name: "Pitch", type: InputActionType.Value);
        pitchAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/upArrow")
            .With("Negative", "<Keyboard>/downArrow");
        pitchAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/w")
            .With("Negative", "<Keyboard>/s");
    }

    protected virtual void OnEnable()
    {
        throttleAction?.Enable();
        pitchAction?.Enable();
    }

    protected virtual void OnDisable()
    {
        throttleAction?.Disable();
        pitchAction?.Disable();
    }

    protected virtual void Start()
    {
        if (airplaneData == null)
        {
            airplaneData = ScriptableObject.CreateInstance<AirplaneDataSO>();
            Debug.LogWarning($"[{GetType().Name}] AirplaneDataSO가 없어 기본값으로 초기화되었습니다.");
        }

        currentSpeed = 0f;
        currentAngle = 0f;
        isGrounded = true;
        isAirborne = false;

        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = airplaneData.gravityScaleValue;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    protected virtual void Update()
    {
        isThrottlingInput = throttleAction != null && throttleAction.IsPressed();
        pitchInput = pitchAction != null ? pitchAction.ReadValue<float>() : 0f;
    }

    protected virtual void FixedUpdate()
    {
        float fdt = Time.fixedDeltaTime;

        UpdateSpeed(fdt);
        UpdateTakeoffState();
        UpdatePitch(fdt);
        ApplyAerodynamics(fdt);
    }

    protected virtual void UpdateSpeed(float fdt)
    {
        if (isThrottlingInput)
        {
            currentSpeed += airplaneData.acceleration * fdt;
        }
        else
        {
            float decel = isGrounded ? airplaneData.dragOnGround : airplaneData.dragOnGround * 0.4f;
            currentSpeed -= decel * fdt;
        }
        currentSpeed = Mathf.Clamp(currentSpeed, 0f, airplaneData.maxSpeed);
    }

    protected virtual void UpdateTakeoffState()
    {
        if (currentSpeed >= airplaneData.takeoffSpeed)
        {
            isAirborne = true;
        }
        else if (isGrounded)
        {
            isAirborne = false;
        }
    }

    protected virtual void UpdatePitch(float fdt)
    {
        float input = pitchInput;

        if (!isGrounded || isAirborne)
        {
            if (isGrounded && input < 0f)
                input = 0f;

            currentAngle += input * airplaneData.pitchSpeed * fdt;
            currentAngle = Mathf.Clamp(currentAngle, -45f, 45f);
        }
        else
        {
            currentAngle = Mathf.MoveTowards(currentAngle, 0f, airplaneData.pitchSpeed * fdt);
        }

        rb.MoveRotation(currentAngle);
    }

    protected virtual void ApplyAerodynamics(float fdt)
    {
        float rad = currentAngle * Mathf.Deg2Rad;
        Vector2 forwardDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        Vector2 velocity = forwardDir * currentSpeed;

        if (isAirborne)
        {
            float liftRatio = Mathf.Clamp01(currentSpeed / airplaneData.takeoffSpeed);
            rb.gravityScale = Mathf.Lerp(airplaneData.gravityScaleValue, 0.15f, liftRatio);
            velocity.y += (currentSpeed * airplaneData.liftForce * Mathf.Sin(rad));
        }
        else
        {
            rb.gravityScale = airplaneData.gravityScaleValue;
            velocity.y = rb.linearVelocity.y;
        }

        rb.linearVelocity = velocity;
    }

    protected virtual void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Runway"))
        {
            isGrounded = true;
        }
    }

    protected virtual void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Runway"))
        {
            isGrounded = false;
        }
    }

    protected virtual void OnDestroy()
    {
        throttleAction?.Dispose();
        pitchAction?.Dispose();
    }
}
