using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private InputAction moveAction;

    void Awake()
    {
        // 코드 내에서 직접 WASD 바인딩을 생성 (별도의 InputActionAsset 파일 없이 바로 작동)
        moveAction = new InputAction("Move", binding: "<Gamepad>/leftStick");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
    }

    void OnEnable()
    {
        moveAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f; // 탑뷰 환경 중력 제거
        }
    }

    void Update()
    {
        // 뉴 인풋 시스템으로부터 Vector2 입력값 읽기 (자동 정규화 지원)
        moveInput = moveAction.ReadValue<Vector2>();
    }

    void FixedUpdate()
    {
        if (rb != null)
        {
            rb.linearVelocity = moveInput * moveSpeed;
            // 구버전 유니티(Unity 2022 이하) 사용 시 아래 코드로 교체하세요:
            // rb.velocity = moveInput * moveSpeed;
        }
        else
        {
            transform.Translate(moveInput * moveSpeed * Time.fixedDeltaTime);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Coin"))
        {
            Destroy(collision.gameObject);
            Debug.Log("동전 획득!");
        }
    }
}
