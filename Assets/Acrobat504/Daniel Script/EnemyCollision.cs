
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

    [Header("Stagger")]
    [Tooltip("피격 시 이동과 공격이 멈추는 그로기 시간(초). 0이면 사용하지 않는다.")]
    [SerializeField] private float staggerTime = 0.35f;

    [Header("Knockback")]
    [Tooltip("넉백이 유지되는 시간(초). 이 동안은 적이 스스로 속도를 멈추지 않는다.")]
    [SerializeField] private float knockbackTime = 0.18f;

    [Tooltip("받은 넉백 세기에 곱해지는 배율. 0이면 밀려나지 않는다.")]
    [SerializeField] private float knockbackResistance = 1f;

    [Header("Wandering")]
    [SerializeField] private float wanderInterval = 2f;
    [SerializeField] private float stopDistance = 0.2f;
    [SerializeField] private float wanderRadius = 3f;

    [Header("Facing")]
    [Tooltip("스프라이트 원본(Scale X가 양수인 상태)이 오른쪽을 보고 그려져 있으면 체크하세요.\n" +
             "왼쪽을 보고 그려져 있으면 체크 해제 (현재 적 아트 기준 기본값).")]
    [SerializeField] private bool spriteFacesRight = false;

    [Header("Hit Sound")]
    [Tooltip("피격 사운드를 재생할 AudioSource")]
    [SerializeField] private AudioSource hitAudioSource;

    [Tooltip("적이 실제로 피격되었을 때 재생할 사운드")]
    [SerializeField] private AudioClip hitSound;

    protected Rigidbody2D rb;
    protected EnemyDetection detection;
    protected EntityHealth health;

    private EnemyState currentState = EnemyState.Idle;

    private float startX;
    private float wanderTargetX;

    private float nextWanderTime;
    protected float nextAttackTime;

    private bool isDead;

    private float desiredFacing = 1f;

    private float staggerEndTime;
    private float knockbackEndTime;

    public bool IsStaggered
    {
        get { return Time.time < staggerEndTime; }
    }

    public bool InKnockback
    {
        get { return Time.time < knockbackEndTime; }
    }

    public void ApplyKnockback(Vector2 direction, float power)
    {
        if (isDead || rb == null || knockbackResistance <= 0f || power <= 0f)
            return;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction = direction.normalized;

        float force = power * knockbackResistance;

        rb.linearVelocity = new Vector2(
            direction.x * force,
            rb.linearVelocity.y + Mathf.Max(0f, direction.y * force * 0.5f)
        );

        knockbackEndTime = Time.time + knockbackTime;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        detection = GetComponent<EnemyDetection>();
        health = GetComponent<EntityHealth>();

        startX = rb.position.x;
        wanderTargetX = startX;

        desiredFacing = transform.localScale.x < 0f ? -1f : 1f;

        if (health != null)
        {
            health.OnDeath(ctx => Die());
            health.OnDamage(ctx => OnStaggerHit(ctx));
        }
    }

    private void OnStaggerHit(EntityHealth.Context ctx)
    {
        if (isDead || ctx.canceled)
            return;

        // 실제 피격되었을 때만 사운드 재생
        if (hitAudioSource != null && hitSound != null)
        {
            hitAudioSource.PlayOneShot(hitSound);
        }

        Stagger(staggerTime);
    }

    public void Stagger(float time)
    {
        if (isDead || time <= 0f)
            return;

        float end = Time.time + time;

        if (end > staggerEndTime)
            staggerEndTime = end;

        OnStaggered();
    }

    protected virtual void OnStaggered()
    {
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
            currentState = IsInAttackRange(xDistance, yDistance)
                ? EnemyState.Attack
                : EnemyState.Detected;

            if (currentState == EnemyState.Attack && !IsStaggered)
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

        if (InKnockback)
            return;

        if (IsStaggered)
        {
            StopHorizontal();
            return;
        }

        if (!CanMove())
        {
            StopHorizontal();
            return;
        }

        if (IsStationary)
        {
            if (detection.IsDetected)
                FaceTarget();

            StopHorizontal();
            return;
        }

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

        float direction = Mathf.Sign(difference);

        if (direction != 0f)
            SetFacingDirection(direction > 0);

        if (Mathf.Abs(difference) <= minDistance)
        {
            StopHorizontal();
            return;
        }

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
        desiredFacing = (right == spriteFacesRight) ? 1f : -1f;
    }

    private void LateUpdate()
    {
        if (isDead)
            return;

        Vector3 scale = transform.localScale;

        float targetX = Mathf.Abs(scale.x) * desiredFacing;

        if (!Mathf.Approximately(scale.x, targetX))
        {
            scale.x = targetX;
            transform.localScale = scale;
        }
    }

    protected virtual bool CanMove()
    {
        return true;
    }

    protected virtual bool IsStationary
    {
        get { return false; }
    }

    protected virtual bool IsInAttackRange(float xDistance, float yDistance)
    {
        return xDistance <= attackRange && yDistance <= attackHeight;
    }

    protected virtual float DestroyDelay
    {
        get { return 1f; }
    }

    protected virtual void OnAttackMove()
    {
        FaceTarget();
        StopHorizontal();
    }

    protected void FaceTarget()
    {
        Transform target = detection.Target;

        if (target == null)
            return;

        SetFacingDirection(target.position.x > rb.position.x);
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

    public virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentState = EnemyState.Dead;

        StopHorizontal();
        rb.simulated = false;

        Destroy(gameObject, DestroyDelay);
    }
}
