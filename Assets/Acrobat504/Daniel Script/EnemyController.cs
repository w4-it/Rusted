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
    [SerializeField] protected float attackCooldown = 1.5f;
    [SerializeField] private int damage = 10;

    [Header("Wandering")]
    [SerializeField] private float wanderInterval = 2f;
    [SerializeField] private float stopDistance = 0.2f;
    [SerializeField] private float wanderRadius = 3f;

    protected Rigidbody2D rb;
    protected EnemyDetection detection;
    protected EntityHealth health;

    private EnemyState currentState = EnemyState.Idle;

    private float startX;
    private float wanderTargetX;

    private float nextWanderTime;
    protected float nextAttackTime;

    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        detection = GetComponent<EnemyDetection>();
        health = GetComponent<EntityHealth>();

        startX = rb.position.x;
        wanderTargetX = startX;

        if (health != null)
            health.OnDeath(ctx => Die());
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
                Chase();
                break;

            case EnemyState.Attack:
                OnAttackMove();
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

    private void MoveHorizontal(float destinationX, float speed, float minDistance = -1f)
    {
        float difference = destinationX - rb.position.x;

        if (minDistance < 0f)
            minDistance = stopDistance;

        if (Mathf.Abs(difference) <= minDistance)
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

    protected void StopHorizontal()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    protected void SetFacingDirection(bool right)
    {
        Vector3 scale = transform.localScale;

        scale.x = Mathf.Abs(scale.x) * (right ? 1f : -1f);

        transform.localScale = scale;
    }

    protected virtual void OnAttackMove()
    {
        Chase();
    }

    protected void Chase()
    {
        if (detection.Target == null)
        {
            StopHorizontal();
            return;
        }

        MoveHorizontal(detection.Target.position.x, moveSpeed, 0.05f);
    }

    protected virtual void Attack()
    {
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
        rb.simulated = false;

        Destroy(gameObject, 1f);
    }
}