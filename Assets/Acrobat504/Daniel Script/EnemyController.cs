using UnityEngine;

// 모든 적의 공통 행동을 담당하는 기본 클래스.
// 감지 결과에 따라 상태를 정하고, 상태에 맞게 움직이고 공격한다.
// 원거리 적처럼 행동이 다른 적은 이 클래스를 상속해서 virtual 함수만 덮어쓴다.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyDetection))]
public class EnemyController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;     // 추격할 때의 속도
    [SerializeField] private float wanderSpeed = 1.5f; // 배회할 때의 속도

    [Header("Combat")]
    [SerializeField] private float attackRange = 1.5f;   // 공격이 닿는 가로 거리
    [SerializeField] private float attackHeight = 1.5f;  // 공격이 닿는 세로 거리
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
    [SerializeField] private float wanderInterval = 2f;  // 다음 목적지를 정하기까지의 간격(초)
    [SerializeField] private float stopDistance = 0.2f;  // 목적지에 이만큼 가까워지면 도착으로 친다
    [SerializeField] private float wanderRadius = 3f;    // 시작 위치에서 벗어날 수 있는 최대 거리

    [Header("Facing")]
    [Tooltip("스프라이트 원본(Scale X가 양수인 상태)이 오른쪽을 보고 그려져 있으면 체크하세요.\n" +
             "왼쪽을 보고 그려져 있으면 체크 해제 (현재 적 아트 기준 기본값).")]
    [SerializeField] private bool spriteFacesRight = false;

    protected Rigidbody2D rb;
    protected EnemyDetection detection;
    protected EntityHealth health;

    private EnemyState currentState = EnemyState.Idle;

    private float startX;        // 처음 놓인 위치. 배회 범위의 중심이 된다
    private float wanderTargetX; // 배회 중 향하고 있는 목적지

    private float nextWanderTime;
    protected float nextAttackTime;

    private bool isDead;

    // 바라봐야 할 방향. 실제 반전은 LateUpdate에서 한 번에 적용한다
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

    // 플레이어 공격에 맞았을 때 밀려나게 한다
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

            // 위로 뜨는 성분만 절반 세기로 더한다. 아래로 처박히지는 않게 Max로 음수를 걸러낸다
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

        // 씬에 배치된 현재 방향을 그대로 이어받는다
        desiredFacing = transform.localScale.x < 0f ? -1f : 1f;

        if (health != null)
        {
            health.OnDeath(ctx => Die());
            health.OnDamage(ctx => OnStaggerHit(ctx));
        }
    }

    private void OnStaggerHit(EntityHealth.Context ctx)
    {
        // 무적 등으로 취소된 피격은 그로기를 걸지 않는다
        if (isDead || ctx.canceled)
            return;

        Stagger(staggerTime);
    }

    // 지정한 시간 동안 행동을 멈춘다
    public void Stagger(float time)
    {
        if (isDead || time <= 0f)
            return;

        float end = Time.time + time;

        // 이미 더 긴 그로기가 걸려 있으면 덮어쓰지 않는다
        if (end > staggerEndTime)
            staggerEndTime = end;

        OnStaggered();
    }

    // 그로기에 걸렸을 때 추가로 할 일. 자식 클래스에서 덮어쓴다
    protected virtual void OnStaggered()
    {
    }

    // 상태 판정은 Update에서, 실제 이동은 FixedUpdate에서 나눠 처리한다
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
            // 사정거리 안이면 공격, 아니면 추격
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

        // 넉백 중에는 아래 처리를 건너뛴다.
        // 그러지 않으면 밀려나자마자 속도가 0으로 지워져 넉백이 보이지 않는다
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

        // 제자리형 적(원거리 등)은 방향만 돌리고 움직이지 않는다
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

    // 배회할 새 목적지를 정한다
    private void UpdateWander()
    {
        // 아직 다음 목적지를 정할 때가 아니면 그대로 둔다
        if (Time.time < nextWanderTime)
            return;

        // 지금 목적지에 아직 도착하지 않았으면 계속 가게 둔다
        if (Mathf.Abs(rb.position.x - wanderTargetX) > stopDistance)
            return;

        float randomOffset = Random.Range(
            -wanderRadius,
            wanderRadius
        );

        // 시작 위치를 기준으로 삼아야 배회하다 멀리 떠내려가지 않는다
        wanderTargetX = startX + randomOffset;

        nextWanderTime = Time.time + wanderInterval;
    }

    // 목표 X좌표를 향해 좌우로 움직인다
    private void MoveHorizontal(float destinationX, float speed, float minDistance = -1f)
    {
        float difference = destinationX - rb.position.x;

        if (minDistance < 0f)
            minDistance = stopDistance;

        float direction = Mathf.Sign(difference);

        // 멈추는 판정보다 방향 설정을 먼저 해야 한다.
        // 순서가 반대면 사정거리에 들어선 순간 방향이 그대로 굳어버린다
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

    // 좌우 속도만 0으로 만든다. 세로 속도(중력)는 건드리지 않는다
    protected void StopHorizontal()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    // 바라볼 방향을 예약한다. 스프라이트 원본 방향을 고려해 부호를 정한다
    protected void SetFacingDirection(bool right)
    {
        desiredFacing = (right == spriteFacesRight) ? 1f : -1f;
    }

    // 반전을 LateUpdate에서 적용하는 이유:
    // Animator는 Update 뒤에 평가되므로, 애니메이션 클립에 Scale 커브가 있으면
    // Update에서 바꾼 방향을 덮어쓴다. LateUpdate는 그 뒤에 실행되어 항상 이긴다
    private void LateUpdate()
    {
        if (isDead)
            return;

        Vector3 scale = transform.localScale;

        float targetX = Mathf.Abs(scale.x) * desiredFacing;

        // 값이 달라졌을 때만 대입한다
        if (!Mathf.Approximately(scale.x, targetX))
        {
            scale.x = targetX;
            transform.localScale = scale;
        }
    }

    // 지금 움직일 수 있는 상태인지. 자식 클래스에서 조건을 추가할 수 있다
    protected virtual bool CanMove()
    {
        return true;
    }

    // true면 제자리에서만 싸운다. 원거리 적이 이것을 켠다
    protected virtual bool IsStationary
    {
        get { return false; }
    }

    // 공격 사정거리 판정. 기본은 사각형 범위이고, 원거리 적은 원형으로 덮어쓴다
    protected virtual bool IsInAttackRange(float xDistance, float yDistance)
    {
        return xDistance <= attackRange && yDistance <= attackHeight;
    }

    // 죽은 뒤 오브젝트가 사라지기까지의 시간. 사망 애니메이션 길이에 맞춰 조정한다
    protected virtual float DestroyDelay
    {
        get { return 1f; }
    }

    // 공격 상태일 때의 움직임.
    // 기본은 바라보고 멈추기다. 계속 추격하게 두면 거리 조절을 못 해 좌우로 떨게 된다
    protected virtual void OnAttackMove()
    {
        FaceTarget();
        StopHorizontal();
    }

    // 대상이 있는 쪽으로 몸을 돌린다
    protected void FaceTarget()
    {
        Transform target = detection.Target;

        if (target == null)
            return;

        SetFacingDirection(target.position.x > rb.position.x);
    }

    // 대상을 향해 달려간다
    protected void Chase()
    {
        if (detection.Target == null)
        {
            StopHorizontal();
            return;
        }

        MoveHorizontal(detection.Target.position.x, moveSpeed, 0.05f);
    }

    // 근접 공격. 자식 클래스에서 다른 방식으로 덮어쓸 수 있다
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

    // 사망 처리
    public virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentState = EnemyState.Dead;

        StopHorizontal();

        // 물리를 꺼서 시체가 밀리거나 떨어지지 않게 고정한다
        rb.simulated = false;

        // 사망 애니메이션이 보일 시간을 준 뒤 제거한다
        Destroy(gameObject, DestroyDelay);
    }
}
