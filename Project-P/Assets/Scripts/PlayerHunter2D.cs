using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHunter2D : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float moveSpeed = 6f;

    [Header("Shooting")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 14f;
    [SerializeField] private float fireCooldown = 0.25f;

    private Rigidbody2D rb;
    private Camera mainCamera;
    private float currentHealth;

    private InputAction moveAction;
    private InputAction aimAction;
    private InputAction fireAction;

    private Vector2 moveInput;
    private Vector2 aimScreenPos;
    private float nextFireTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        mainCamera = Camera.main;
        currentHealth = maxHealth;

        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        aimAction = new InputAction("Aim", InputActionType.Value, "<Mouse>/position");
        fireAction = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        aimAction.Enable();
        fireAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        aimAction.Disable();
        fireAction.Disable();
    }

    private void OnDestroy()
    {
        moveAction?.Dispose();
        aimAction?.Dispose();
        fireAction?.Dispose();
    }

    private void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>().normalized;
        aimScreenPos = aimAction.ReadValue<Vector2>();

        AimAtMouse();

        if (fireAction.WasPressedThisFrame() && Time.time >= nextFireTime)
        {
            Fire();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }

    private void AimAtMouse()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(new Vector3(aimScreenPos.x, aimScreenPos.y, 0f));
        Vector2 direction = (Vector2)mouseWorld - rb.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void Fire()
    {
        if (bulletPrefab == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + transform.right * 0.6f;
        GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, transform.rotation);

        if (bulletObj.TryGetComponent<Bullet2D>(out var bullet))
        {
            bullet.Initialize(transform.right, bulletSpeed);
        }
    }

    public void TakeDamage(float amount)
    {
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Debug.Log($"[플레이어 피격] 남은 체력: {currentHealth}/{maxHealth}");
        if (currentHealth <= 0f)
        {
            Debug.Log("[게임 오버] 플레이어가 쓰러졌습니다!");
        }
    }
}
