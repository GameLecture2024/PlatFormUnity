using UnityEngine;
using UnityEngine.InputSystem;

public class Car : MonoBehaviour
{
    [Header("이동 설정")]
    [Tooltip("자동차의 최고 이동 속도")]
    public float moveSpeed = 6f;

    [Tooltip("가속 및 감속의 부드러움 정도")]
    public float acceleration = 12f;

    [Tooltip("자동으로 오른쪽(+X) 방향으로 이동할지 여부")]
    public bool autoMove = false;

    [Header("부품 연결 (비워두면 자식 이름에서 자동 탐색)")]
    public Top topPart;
    public Bottom bottomPart;
    public Window windowPart;
    public BackWheel backWheelPart;
    public FrontWheel frontWheelPart;

    private InputAction moveAction;
    private float currentVelocityX = 0f;

    private void Awake()
    {
        // 뉴 인풋 시스템 InputAction 자동 설정
        moveAction = new InputAction(name: "Move", type: InputActionType.Value, expectedControlType: "Axis");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick/x");

        SetupParts();
    }

    private void SetupParts()
    {
        // 자식 오브젝트 이름으로 각 부품을 찾아 해당 클래스 컴포넌트 자동 부착 및 연결
        if (topPart == null) topPart = GetOrAddPart<Top>("Top");
        if (bottomPart == null) bottomPart = GetOrAddPart<Bottom>("Bottom");
        if (windowPart == null) windowPart = GetOrAddPart<Window>("Window");
        if (backWheelPart == null) backWheelPart = GetOrAddPart<BackWheel>("BackWheel");
        if (frontWheelPart == null) frontWheelPart = GetOrAddPart<FrontWheel>("FrontWheel");
    }

    private T GetOrAddPart<T>(string partName) where T : Component
    {
        T existing = GetComponentInChildren<T>();
        if (existing != null) return existing;

        Transform child = transform.Find(partName);
        if (child != null)
        {
            return child.gameObject.AddComponent<T>();
        }
        return null;
    }

    private void OnEnable()
    {
        moveAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
    }

    private void OnDestroy()
    {
        moveAction.Dispose();
    }

    private void Update()
    {
        float inputX = autoMove ? 1f : moveAction.ReadValue<float>();
        float targetVelocityX = inputX * moveSpeed;

        // 부드러운 가속 및 감속 적용
        currentVelocityX = Mathf.MoveTowards(currentVelocityX, targetVelocityX, acceleration * Time.deltaTime);

        // X축 방향 이동
        transform.Translate(new Vector3(currentVelocityX * Time.deltaTime, 0f, 0f));

        // 각 부품에 현재 속도와 가속 상태 전달하여 생동감 부여
        float accelerationDelta = targetVelocityX - currentVelocityX;

        if (topPart != null) topPart.Animate(currentVelocityX, accelerationDelta);
        if (bottomPart != null) bottomPart.Animate(currentVelocityX, accelerationDelta);
        if (windowPart != null) windowPart.Animate(currentVelocityX, accelerationDelta);
        if (backWheelPart != null) backWheelPart.RotateWheel(currentVelocityX);
        if (frontWheelPart != null) frontWheelPart.RotateWheel(currentVelocityX);
    }
}
