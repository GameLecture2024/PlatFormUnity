using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Airplane2DController : MonoBehaviour
{
    [Header("비행기 데이터 에셋 (ScriptableObject)")]
    public AirplaneDataSO airplaneData;

    private Rigidbody2D rb;
    private InputAction throttleAction;
    private InputAction pitchAction;

    private float currentSpeed;
    private bool isGrounded;
    private bool isAirborne;

    void Start()
    {
        if (airplaneData == null)
        {
            airplaneData = ScriptableObject.CreateInstance<AirplaneDataSO>();
            Debug.LogWarning("[Airplane2DController] AirplaneDataSO가 연결되지 않아 기본 데이터로 초기화되었습니다.");
        }

        currentSpeed = 0f;
        isGrounded = true;
        isAirborne = false;

        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = airplaneData.gravityScaleValue;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        throttleAction = new InputAction(name: "Throttle", type: InputActionType.Button);
        throttleAction.AddBinding("<Keyboard>/space");
        throttleAction.Enable();

        pitchAction = new InputAction(name: "Pitch", type: InputActionType.Value);
        pitchAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/upArrow")
            .With("Negative", "<Keyboard>/downArrow");
        pitchAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/w")
            .With("Negative", "<Keyboard>/s");
        pitchAction.Enable();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool isThrottling = throttleAction.IsPressed();
        float pitchInput = pitchAction.ReadValue<float>();

        if (isThrottling)
        {
            currentSpeed += airplaneData.acceleration * dt;
        }
        else
        {
            float decel = isGrounded ? airplaneData.dragOnGround : airplaneData.dragOnGround * 0.4f;
            currentSpeed -= decel * dt;
        }
        currentSpeed = Mathf.Clamp(currentSpeed, 0f, airplaneData.maxSpeed);

        if (currentSpeed >= airplaneData.takeoffSpeed)
        {
            isAirborne = true;
        }
        else if (isGrounded)
        {
            isAirborne = false;
        }

        float currentAngle = transform.eulerAngles.z;
        if (currentAngle > 180f) currentAngle -= 360f;

        if (!isGrounded || isAirborne)
        {
            if (isGrounded && pitchInput < 0f)
                pitchInput = 0f;

            currentAngle += pitchInput * airplaneData.pitchSpeed * dt;
            currentAngle = Mathf.Clamp(currentAngle, -45f, 45f);
            transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);
        }
        else
        {
            currentAngle = Mathf.MoveTowards(currentAngle, 0f, airplaneData.pitchSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);
        }

        Vector2 forwardDir = transform.right;
        Vector2 velocity = forwardDir * currentSpeed;

        if (isAirborne)
        {
            float liftRatio = Mathf.Clamp01(currentSpeed / airplaneData.takeoffSpeed);
            rb.gravityScale = Mathf.Lerp(airplaneData.gravityScaleValue, 0.15f, liftRatio);
            velocity.y += (currentSpeed * airplaneData.liftForce * Mathf.Sin(currentAngle * Mathf.Deg2Rad));
        }
        else
        {
            rb.gravityScale = airplaneData.gravityScaleValue;
            velocity.y = rb.linearVelocity.y;
        }

        rb.linearVelocity = velocity;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Runway"))
        {
            isGrounded = true;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Runway"))
        {
            isGrounded = false;
        }
    }

    private void OnDestroy()
    {
        throttleAction?.Disable();
        throttleAction?.Dispose();
        pitchAction?.Disable();
        pitchAction?.Dispose();
    }
}
