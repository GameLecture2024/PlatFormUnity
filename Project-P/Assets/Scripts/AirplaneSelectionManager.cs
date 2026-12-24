using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class AirplaneSelectionManager : MonoBehaviour
{
    [Header("5개 비행기 Prefab Variant 목록")]
    public GameObject[] airplanePrefabs;

    [Header("스폰 및 카메라 참조")]
    public Vector3 spawnPosition = new Vector3(0f, -0.8f, 0f);
    public SideViewCameraFollow cameraFollow;

    [Header("출발 전 선택 UI")]
    public GameObject selectionPanel;
    public Text selectedInfoText;
    public Button startFlightButton;

    private int selectedIndex = 0;
    private GameObject currentAirplaneInstance;
    private InputAction quickSelectAction;
    private InputAction confirmStartAction;

    void Awake()
    {
        quickSelectAction = new InputAction(name: "QuickSelect", type: InputActionType.Value);
        quickSelectAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/rightArrow")
            .With("Negative", "<Keyboard>/leftArrow");
        quickSelectAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/d")
            .With("Negative", "<Keyboard>/a");

        confirmStartAction = new InputAction(name: "ConfirmStart", type: InputActionType.Button);
        confirmStartAction.AddBinding("<Keyboard>/enter");
        confirmStartAction.AddBinding("<Keyboard>/space");
    }

    void OnEnable()
    {
        quickSelectAction?.Enable();
        confirmStartAction?.Enable();
        if (quickSelectAction != null) quickSelectAction.performed += OnQuickSelectPerformed;
        if (confirmStartAction != null) confirmStartAction.performed += OnConfirmStartPerformed;
    }

    void OnDisable()
    {
        if (quickSelectAction != null) quickSelectAction.performed -= OnQuickSelectPerformed;
        if (confirmStartAction != null) confirmStartAction.performed -= OnConfirmStartPerformed;
        quickSelectAction?.Disable();
        confirmStartAction?.Disable();
    }

    void Start()
    {
        if (startFlightButton != null)
        {
            startFlightButton.onClick.AddListener(StartFlight);
        }

        SelectAirplane(0);
    }

    private void OnQuickSelectPerformed(InputAction.CallbackContext ctx)
    {
        if (selectionPanel == null || !selectionPanel.activeSelf || airplanePrefabs == null || airplanePrefabs.Length == 0)
            return;

        float val = ctx.ReadValue<float>();
        if (val > 0.5f)
        {
            SelectAirplane((selectedIndex + 1) % airplanePrefabs.Length);
        }
        else if (val < -0.5f)
        {
            SelectAirplane((selectedIndex - 1 + airplanePrefabs.Length) % airplanePrefabs.Length);
        }
    }

    private void OnConfirmStartPerformed(InputAction.CallbackContext ctx)
    {
        if (selectionPanel != null && selectionPanel.activeSelf)
        {
            StartFlight();
        }
    }

    public void SelectAirplane(int index)
    {
        if (airplanePrefabs == null || index < 0 || index >= airplanePrefabs.Length) return;
        selectedIndex = index;

        if (currentAirplaneInstance != null)
        {
            Destroy(currentAirplaneInstance);
        }

        currentAirplaneInstance = Instantiate(airplanePrefabs[index], spawnPosition, Quaternion.identity);

        AirplaneBaseController controller = currentAirplaneInstance.GetComponent<AirplaneBaseController>();
        Rigidbody2D rb = currentAirplaneInstance.GetComponent<Rigidbody2D>();
        if (controller != null) controller.enabled = false;
        if (rb != null) rb.simulated = false;

        if (cameraFollow != null)
        {
            cameraFollow.target = currentAirplaneInstance.transform;
        }

        if (selectedInfoText != null && controller != null && controller.airplaneData != null)
        {
            AirplaneDataSO data = controller.airplaneData;
            selectedInfoText.text =
                $"<b>[{data.airplaneName}]</b>\n{data.description}\n" +
                $"최고속도: {data.maxSpeed} | 가속력: {data.acceleration} | 이륙속도: {data.takeoffSpeed} | 선회: {data.pitchSpeed}";
        }
    }

    public void StartFlight()
    {
        if (currentAirplaneInstance == null) return;

        AirplaneBaseController controller = currentAirplaneInstance.GetComponent<AirplaneBaseController>();
        Rigidbody2D rb = currentAirplaneInstance.GetComponent<Rigidbody2D>();

        if (rb != null) rb.simulated = true;
        if (controller != null) controller.enabled = true;

        if (selectionPanel != null)
        {
            selectionPanel.SetActive(false);
        }
    }

    void OnDestroy()
    {
        quickSelectAction?.Dispose();
        confirmStartAction?.Dispose();
    }
}
