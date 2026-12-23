using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class HerbivoreAI2D : MonoBehaviour
{
    public enum MovementTrait
    {
        Land,
        Swim,
        Fly
    }

    [Header("Species Profile (Override in Prefab Variants)")]
    [SerializeField] private string speciesName = "초식동물(원본)";
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float detectRadius = 5.5f;
    [SerializeField] private float safeRadius = 9f;
    [SerializeField] private int scoreValue = 100;

    [Header("Locomotion Traits (Land / Swim / Fly)")]
    [SerializeField] private MovementTrait movementTrait = MovementTrait.Land;
    [SerializeField] private float swimSpeedMultiplier = 1.25f;
    [SerializeField] private float flyHeightAmplitude = 0.25f;
    [SerializeField] private float flyFrequency = 4f;

    [Header("Counter-Attack Settings")]
    [SerializeField] private bool canAttack = false;
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float chargeSpeedMultiplier = 1.35f;

    [Header("Wander Settings")]
    [SerializeField] private float wanderSpeedRatio = 0.35f;
    [SerializeField] private float wanderChangeInterval = 2f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Transform playerTransform;
    private float currentHealth;
    private bool isAlerted;
    private Vector2 wanderDirection;
    private float wanderTimer;
    private float nextAttackTime;
    private bool inWater;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        currentHealth = maxHealth;

        if (movementTrait == MovementTrait.Fly && col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Start()
    {
        FindPlayer();
        PickNewWanderDirection();
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null) FindPlayer();

        if (playerTransform != null)
        {
            float distance = Vector2.Distance(rb.position, playerTransform.position);

            if (!isAlerted && distance <= detectRadius)
            {
                isAlerted = true;
            }
            else if (isAlerted && distance >= safeRadius)
            {
                isAlerted = false;
                PickNewWanderDirection();
            }

            if (isAlerted && canAttack && distance <= attackRange && Time.time >= nextAttackTime)
            {
                PerformAttack();
                nextAttackTime = Time.time + attackCooldown;
            }
        }

        if (!isAlerted)
        {
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f)
            {
                PickNewWanderDirection();
            }
        }
    }

    private void FixedUpdate()
    {
        float effectiveSpeed = moveSpeed;

        if (movementTrait == MovementTrait.Swim)
        {
            effectiveSpeed *= inWater ? swimSpeedMultiplier : 0.55f;
        }

        Vector2 velocity;
        if (isAlerted && playerTransform != null)
        {
            Vector2 toPlayer = (Vector2)playerTransform.position - rb.position;
            if (canAttack)
            {
                float dist = toPlayer.magnitude;
                velocity = dist > attackRange * 0.8f
                    ? toPlayer.normalized * (effectiveSpeed * chargeSpeedMultiplier)
                    : Vector2.zero;
            }
            else
            {
                velocity = (-toPlayer).normalized * effectiveSpeed;
            }
        }
        else
        {
            velocity = wanderDirection * (effectiveSpeed * wanderSpeedRatio);
        }

        if (movementTrait == MovementTrait.Fly)
        {
            float hoverOffset = Mathf.Cos(Time.time * flyFrequency) * flyHeightAmplitude;
            velocity.y += hoverOffset;
        }

        rb.linearVelocity = velocity;

        if (velocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void PerformAttack()
    {
        if (playerTransform == null) return;

        if (playerTransform.TryGetComponent<PlayerHunter2D>(out var playerHunter))
        {
            playerHunter.TakeDamage(attackDamage);
        }
        Debug.Log($"[반격] {speciesName}이(가) 플레이어를 공격! (피해량: {attackDamage})");
    }

    private void PickNewWanderDirection()
    {
        wanderTimer = wanderChangeInterval;
        wanderDirection = Random.value > 0.3f ? Random.insideUnitCircle.normalized : Vector2.zero;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        isAlerted = true;

        if (currentHealth <= 0f)
        {
            Debug.Log($"[사냥 성공] {speciesName} 처치! (+{scoreValue}점)");
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Water") || other.name.Contains("Water"))
        {
            inWater = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Water") || other.name.Contains("Water"))
        {
            inWater = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, safeRadius);
        if (canAttack)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
