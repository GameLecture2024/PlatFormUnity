using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class MassShiftBreakerCore : MonoBehaviour
{
    public enum EntityRole
    {
        Player,
        PinballBumper,
        ArmoredTarget,
        AccelGate,
        AntiGravityZone
    }

    [Header("Role Configuration")]
    [SerializeField] private EntityRole role = EntityRole.Player;

    [Header("Player Physics Settings")]
    [SerializeField] private float lightMass = 1.0f;
    [SerializeField] private float heavyMass = 12.0f;
    [SerializeField] private float lightGravity = 0.8f;
    [SerializeField] private float heavyGravity = 3.5f;
    [SerializeField] private float lightLinearDamping = 0.4f;
    [SerializeField] private float heavyLinearDamping = 0.1f;
    [SerializeField] private float brakeLinearDamping = 6.0f;
    [SerializeField] private float lightAngularDamping = 0.5f;
    [SerializeField] private float heavyAngularDamping = 2.0f;

    [Header("Player Propulsion & Recoil")]
    [SerializeField] private float dashImpulse = 18.0f;
    [SerializeField] private float recoilImpulse = 14.0f;
    [SerializeField] private float maxEnergy = 100.0f;
    [SerializeField] private float dashEnergyCost = 20.0f;
    [SerializeField] private float energyRegenPerSec = 15.0f;

    [Header("Material Properties (Runtime PhysicsMaterial2D)")]
    [SerializeField] private float lightBounciness = 0.85f;
    [SerializeField] private float lightFriction = 0.1f;
    [SerializeField] private float heavyBounciness = 0.25f;
    [SerializeField] private float heavyFriction = 0.6f;

    [Header("Target & Gimmick Settings")]
    [SerializeField] private float breakImpactThreshold = 45.0f;
    [SerializeField] private float bumperBounciness = 1.3f;
    [SerializeField] private float bumperEnergyGain = 20.0f;
    [SerializeField] private float accelGateForce = 35.0f;

    private Rigidbody2D rb;
    private Collider2D col;
    private PhysicsMaterial2D runtimeMat;
    private Camera mainCam;

    private InputAction aimAction;
    private InputAction dashAction;
    private InputAction heavyShiftAction;
    private InputAction recoilBrakeAction;

    private bool isHeavyMode;
    private float currentEnergy;
    private float originalGravityScale;

    public bool IsHeavyMode => isHeavyMode;
    public float CurrentEnergy => currentEnergy;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        mainCam = Camera.main;

        runtimeMat = new PhysicsMaterial2D($"{gameObject.name}_Mat");
        col.sharedMaterial = runtimeMat;

        ConfigureRole();

        if (role == EntityRole.Player)
        {
            InitializeEmbeddedInput();
        }
    }

    private void ConfigureRole()
    {
        switch (role)
        {
            case EntityRole.Player:
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                col.isTrigger = false;
                currentEnergy = maxEnergy;
                ApplyPlayerMassMode(false);
                break;

            case EntityRole.PinballBumper:
                rb.bodyType = RigidbodyType2D.Static;
                col.isTrigger = false;
                runtimeMat.bounciness = bumperBounciness;
                runtimeMat.friction = 0.0f;
                break;

            case EntityRole.ArmoredTarget:
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.mass = 8.0f;
                rb.linearDamping = 2.0f;
                rb.angularDamping = 1.5f;
                rb.gravityScale = 0.0f;
                col.isTrigger = false;
                runtimeMat.bounciness = 0.4f;
                runtimeMat.friction = 0.4f;
                break;

            case EntityRole.AccelGate:
                rb.bodyType = RigidbodyType2D.Kinematic;
                col.isTrigger = true;
                break;

            case EntityRole.AntiGravityZone:
                rb.bodyType = RigidbodyType2D.Static;
                col.isTrigger = true;
                break;
        }
    }

    private void InitializeEmbeddedInput()
    {
        aimAction = new InputAction("Aim", InputActionType.Value);
        aimAction.AddBinding("<Mouse>/position");
        aimAction.AddBinding("<Gamepad>/leftStick");

        dashAction = new InputAction("Dash", InputActionType.Button);
        dashAction.AddBinding("<Mouse>/leftButton");
        dashAction.AddBinding("<Gamepad>/buttonSouth");

        heavyShiftAction = new InputAction("HeavyShift", InputActionType.Button);
        heavyShiftAction.AddBinding("<Mouse>/rightButton");
        heavyShiftAction.AddBinding("<Keyboard>/space");
        heavyShiftAction.AddBinding("<Gamepad>/rightTrigger");

        recoilBrakeAction = new InputAction("RecoilBrake", InputActionType.Button);
        recoilBrakeAction.AddBinding("<Keyboard>/leftShift");
        recoilBrakeAction.AddBinding("<Gamepad>/leftTrigger");

        dashAction.performed += OnDashPerformed;
        heavyShiftAction.started += _ => ApplyPlayerMassMode(true);
        heavyShiftAction.canceled += _ => ApplyPlayerMassMode(false);
    }

    private void OnEnable()
    {
        if (role != EntityRole.Player) return;
        aimAction?.Enable();
        dashAction?.Enable();
        heavyShiftAction?.Enable();
        recoilBrakeAction?.Enable();
    }

    private void OnDisable()
    {
        if (role != EntityRole.Player) return;
        aimAction?.Disable();
        dashAction?.Disable();
        heavyShiftAction?.Disable();
        recoilBrakeAction?.Disable();
    }

    private void OnDestroy()
    {
        if (role == EntityRole.Player)
        {
            aimAction?.Dispose();
            dashAction?.Dispose();
            heavyShiftAction?.Dispose();
            recoilBrakeAction?.Dispose();
        }
        if (runtimeMat != null)
        {
            Destroy(runtimeMat);
        }
    }

    private void ApplyPlayerMassMode(bool heavy)
    {
        isHeavyMode = heavy;
        rb.mass = heavy ? heavyMass : lightMass;
        rb.gravityScale = heavy ? heavyGravity : lightGravity;
        rb.angularDamping = heavy ? heavyAngularDamping : lightAngularDamping;
        runtimeMat.bounciness = heavy ? heavyBounciness : lightBounciness;
        runtimeMat.friction = heavy ? heavyFriction : lightFriction;
        col.sharedMaterial = runtimeMat;
    }

    private void OnDashPerformed(InputAction.CallbackContext ctx)
    {
        if (currentEnergy < dashEnergyCost) return;

        Vector2 dir = GetAimDirection();
        if (dir.sqrMagnitude < 0.001f) return;

        currentEnergy -= dashEnergyCost;

        Vector2 forceDir = isHeavyMode ? -dir : dir;
        float impulse = isHeavyMode ? recoilImpulse : dashImpulse;

        rb.linearVelocity *= 0.35f;
        rb.AddForce(forceDir * impulse, ForceMode2D.Impulse);
    }

    private Vector2 GetAimDirection()
    {
        Vector2 inputVal = aimAction.ReadValue<Vector2>();

        if (aimAction.activeControl != null && aimAction.activeControl.device is Gamepad)
        {
            return inputVal.normalized;
        }

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return Vector2.up;

        float zDepth = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(inputVal.x, inputVal.y, zDepth));
        return ((Vector2)worldPos - rb.position).normalized;
    }

    private void FixedUpdate()
    {
        if (role != EntityRole.Player) return;

        currentEnergy = Mathf.Min(maxEnergy, currentEnergy + energyRegenPerSec * Time.fixedDeltaTime);

        if (recoilBrakeAction.IsPressed())
        {
            rb.linearDamping = brakeLinearDamping;
        }
        else
        {
            rb.linearDamping = isHeavyMode ? heavyLinearDamping : lightLinearDamping;
        }
    }

    public void AddEnergy(float amount)
    {
        if (role != EntityRole.Player) return;
        currentEnergy = Mathf.Clamp(currentEnergy + amount, 0f, maxEnergy);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        MassShiftBreakerCore otherCore = collision.gameObject.GetComponent<MassShiftBreakerCore>();
        if (otherCore == null) return;

        if (role == EntityRole.PinballBumper && otherCore.role == EntityRole.Player)
        {
            float impactPower = collision.rigidbody.mass * collision.relativeVelocity.magnitude;
            if (otherCore.IsHeavyMode && impactPower >= breakImpactThreshold)
            {
                Destroy(gameObject);
            }
            else
            {
                otherCore.AddEnergy(bumperEnergyGain);
            }
        }
        else if (role == EntityRole.ArmoredTarget && otherCore.role == EntityRole.Player)
        {
            float impactPower = collision.rigidbody.mass * collision.relativeVelocity.magnitude;
            if (otherCore.IsHeavyMode && impactPower >= breakImpactThreshold)
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (role == EntityRole.AntiGravityZone)
        {
            MassShiftBreakerCore player = other.GetComponent<MassShiftBreakerCore>();
            if (player != null && player.role == EntityRole.Player)
            {
                Rigidbody2D playerRb = other.attachedRigidbody;
                if (playerRb != null)
                {
                    playerRb.gravityScale = -Mathf.Abs(playerRb.gravityScale);
                }
            }
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (role == EntityRole.AccelGate)
        {
            Rigidbody2D targetRb = other.attachedRigidbody;
            if (targetRb != null)
            {
                Vector2 dir = targetRb.linearVelocity.sqrMagnitude > 0.01f
                    ? targetRb.linearVelocity.normalized
                    : (Vector2)transform.right;
                targetRb.AddForce(dir * accelGateForce, ForceMode2D.Force);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (role == EntityRole.AntiGravityZone)
        {
            MassShiftBreakerCore player = other.GetComponent<MassShiftBreakerCore>();
            if (player != null && player.role == EntityRole.Player)
            {
                Rigidbody2D playerRb = other.attachedRigidbody;
                if (playerRb != null)
                {
                    playerRb.gravityScale = Mathf.Abs(playerRb.gravityScale);
                }
            }
        }
    }
}
