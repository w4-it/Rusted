using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyDetection))]
public class EnemyController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float wanderSpeed = 1.5f;

    [Header("Combat")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackHeight = 1.5f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private int damage = 10;

    [Header("Wandering")]
    [SerializeField] private float wanderInterval = 2f;
    [SerializeField] private float stopDistance = 0.2f;
    [SerializeField] private float wanderRadius = 3f;

    private Rigidbody2D rb;
    private EnemyDetection detection;

    private EnemyState currentState = EnemyState.Idle;

    private float startX;
    private float wanderTargetX;

    private float nextWanderTime;
    private float nextAttackTime;

    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        detection = GetComponent<EnemyDetection>();

        startX = rb.position.x;
        wanderTargetX = startX;
    }

    private void Update()
    {
        if (isDead)
            return;

        Transform target = detection.Target;

        if (target == null)
        {
            currentState = EnemyState.Idle;
            return;
        }

        float xDistance = Mathf.Abs(
            target.position.x - rb.position.x
        );

        float yDistance = Mathf.Abs(
            target.position.y - rb.position.y
        );

        if (detection.IsDetected)
        {
            currentState =
                xDistance <= attackRange &&
                yDistance <= attackHeight
                ? EnemyState.Attack
                : EnemyState.Detected;

            if (currentState == EnemyState.Attack)
            {
                Attack();
            }
        }
        else if (detection.IsSuspicious)
        {
            currentState = EnemyState.Suspicious;
            UpdateWander();
        }
        else
        {
            currentState = EnemyState.Idle;
        }
    }

    private void FixedUpdate()
    {
        if (isDead)
            return;

        switch (currentState)
        {
            case EnemyState.Suspicious:
                MoveHorizontal(wanderTargetX, wanderSpeed);
                break;

            case EnemyState.Detected:
                if (detection.Target != null)
                {
                    MoveHorizontal(
                        detection.Target.position.x,
                        moveSpeed
                    );
                }
                else
                {
                    StopHorizontal();
                }
                break;

            default:
                StopHorizontal();
                break;
        }
    }

    private void UpdateWander()
    {
        if (Time.time < nextWanderTime)
            return;

        if (Mathf.Abs(rb.position.x - wanderTargetX) > stopDistance)
            return;

        float randomOffset = Random.Range(
            -wanderRadius,
            wanderRadius
        );

        wanderTargetX = startX + randomOffset;

        nextWanderTime = Time.time + wanderInterval;
    }

    private void MoveHorizontal(float destinationX, float speed)
    {
        float difference = destinationX - rb.position.x;

        if (Mathf.Abs(difference) <= stopDistance)
        {
            StopHorizontal();
            return;
        }

        float direction = Mathf.Sign(difference);

        SetFacingDirection(direction > 0);

        rb.linearVelocity = new Vector2(
            direction * speed,
            rb.linearVelocity.y
        );
    }

    private void StopHorizontal()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    private void SetFacingDirection(bool right)
    {
        Vector3 scale = transform.localScale;

        scale.x = Mathf.Abs(scale.x) * (right ? 1f : -1f);

        transform.localScale = scale;
    }

    private void Attack()
    {
        StopHorizontal();

        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;

        Transform target = detection.Target;

        if (target == null)
            return;

        IDamageable damageable =
            target.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(damage);
        }
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentState = EnemyState.Dead;

        StopHorizontal();

        Destroy(gameObject, 1f);
    }
}