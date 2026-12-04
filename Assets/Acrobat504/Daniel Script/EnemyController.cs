
using UnityEngine;

// 모든 적의 공통 행동을 담당하는 기본 클래스.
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
    [SerializeField] private float staggerTime = 0.35f;

    [Header("Knockback")]
    [SerializeField] private float knockbackTime = 0.18f;
    [SerializeField] private float knockbackResistance = 1f;

    [Header("Wandering")]
    [SerializeField] private float wanderInterval = 2f;
    [SerializeField] private float stopDistance = 0.2f;
    [SerializeField] private float wanderRadius = 3f;

    [Header("Facing")]
    [SerializeField] private bool spriteFacesRight = false;

    protected Rigidbody2D rb;
    protected EnemyDetection detection;
    protected EntityHealth health;

    // 한 번 공격 범위에 들어온 플레이어를 기억한다.
    protected Transform rememberedTarget;

    // 타깃을 고정했는지 확인한다.
    private bool hasLockedTarget;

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

    // 자식 클래스에서도 현재 기억한 타깃을 사용할 수 있다.
    protected Transform CurrentTarget
    {
        get { return rememberedTarget; }
    }

    // 넉백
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
            rb.linearVelocity.y +
            Mathf.Max(0f, direction.y * force * 0.5f)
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

        Stagger(staggerTime);
    }

    // 그로기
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

    // 상태 판정
    private void Update()
    {
        if (isDead)
            return;

        // 이미 타깃을 고정했다면 공격 범위와 감지 범위를 무시한다.
        if (hasLockedTarget)
        {
            if (rememberedTarget == null)
            {
                currentState = EnemyState.Idle;
                return;
            }

            currentState = EnemyState.Attack;

            if (!IsStaggered)
            {
                Attack();
            }

            return;
        }

        // 아직 타깃을 고정하지 않았다면 기존 감지 시스템 사용.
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
            // 플레이어가 처음 공격 범위에 들어오면 타깃 고정.
            if (IsInAttackRange(xDistance, yDistance))
            {
                rememberedTarget = target;
                hasLockedTarget = true;

                currentState = EnemyState.Attack;

                if (!IsStaggered)
                {
                    Attack();
                }
            }
            else
            {
                currentState = EnemyState.Detected;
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

        // 제자리형 적은 기억한 플레이어를 계속 조준한다.
        if (IsStationary)
        {
            if (hasLockedTarget && rememberedTarget != null)
                FaceTarget();

            else if (detection.IsDetected)
                FaceDetectedTarget();

            StopHorizontal();
            return;
        }

        // 아래는 기존 이동 시스템 유지.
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

    // 배회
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

    // 좌우 이동
    private void MoveHorizontal(
        float destinationX,
        float speed,
        float minDistance = -1f)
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

    // 좌우 속도 정지
    protected void StopHorizontal()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    // 방향 설정
    protected void SetFacingDirection(bool right)
    {
        desiredFacing = (right == spriteFacesRight) ? 1f : -1f;
    }

    // 방향 적용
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

    // 이동 가능 여부
    protected virtual bool CanMove()
    {
        return true;
    }

    // 제자리형 적 여부
    protected virtual bool IsStationary
    {
        get { return false; }
    }

    // 공격 범위 판정
    protected virtual bool IsInAttackRange(
        float xDistance,
        float yDistance)
    {
        return xDistance <= attackRange &&
               yDistance <= attackHeight;
    }

    // 사망 후 제거 시간
    protected virtual float DestroyDelay
    {
        get { return 1f; }
    }

    // 공격 상태 이동
    protected virtual void OnAttackMove()
    {
        FaceTarget();
        StopHorizontal();
    }

    // 기억한 플레이어 조준
    protected void FaceTarget()
    {
        if (rememberedTarget == null)
            return;

        SetFacingDirection(
            rememberedTarget.position.x > rb.position.x
        );
    }

    // 아직 고정하지 않은 타깃 조준
    private void FaceDetectedTarget()
    {
        Transform target = detection.Target;

        if (target == null)
            return;

        SetFacingDirection(
            target.position.x > rb.position.x
        );
    }

    // 기존 추격
    protected void Chase()
    {
        if (detection.Target == null)
        {
            StopHorizontal();
            return;
        }

        MoveHorizontal(
            detection.Target.position.x,
            moveSpeed,
            0.05f
        );
    }

    // 공격
    protected virtual void Attack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;

        Transform target = rememberedTarget;

        if (target == null)
            return;

        IDamageable damageable =
            target.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(damage);
        }
    }

    // 사망 처리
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
