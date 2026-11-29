
using System.Collections;
using UnityEngine;

// 제자리에서 탄환을 쏘는 원거리 적. 엘리트 적도 이 클래스를 쓴다.
// 조준 시작 → 조준 → 발사 순서로 애니메이션과 발사 타이밍을 코루틴으로 맞춘다.
// 산탄(동시에 여러 발)과 연사(간격을 두고 여러 번)를 둘 다 지원한다.
public class RangedEnemyController : EnemyController
{
    [Header("Ranged")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Transform firePoint;      // 탄이 생성될 위치. 비우면 자기 위치
    [SerializeField] private Vector2 aimOffset;        // 조준점 보정. 발밑이 아니라 몸통을 노리게 한다
    [SerializeField] private int projectileDamage = 1;

    [Header("Multi Shot")]
    [Tooltip("한 번 발사할 때 동시에 나가는 탄환 수 (산탄)")]
    [SerializeField, Min(1)] private int projectileCount = 1;

    [Tooltip("산탄이 퍼지는 전체 각도(도). 0이면 전부 같은 방향으로 겹쳐서 나간다.")]
    [SerializeField, Min(0f)] private float spreadAngle = 0f;

    [Tooltip("탄마다 추가로 섞이는 무작위 각도(도). 0이면 항상 일정한 패턴.")]
    [SerializeField, Min(0f)] private float randomSpread = 0f;

    [Tooltip("한 번의 공격에서 연속으로 발사하는 횟수 (연사)")]
    [SerializeField, Min(1)] private int burstCount = 1;

    [Tooltip("연사 간격(초)")]
    [SerializeField, Min(0f)] private float burstInterval = 0.12f;

    [Tooltip("연사할 때 발사 애니메이션을 발마다 다시 재생한다.")]
    [SerializeField] private bool replayFireAnimation = true;

    // Animator 상태 이름. 적마다 클립 이름이 다를 수 있어 인스펙터에서 지정한다
    [Header("Animator State")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string aimStartState = "Aim_start";
    [SerializeField] private string aimingState = "Aiming";
    [SerializeField] private string fireState = "Fire";
    [SerializeField] private string hitState = "hit";
    [SerializeField] private string deadState = "dead";

    // 각 단계가 유지되는 시간. 실제 애니메이션 클립 길이에 맞춰야 자연스럽다
    [Header("Animation Time (sec)")]
    [SerializeField] private float aimStartTime = 0.4f;
    [SerializeField] private float aimingTime = 0.6f;
    [SerializeField] private float fireSpawnDelay = 0.1f;  // 발사 모션 시작 후 실제로 탄이 나가기까지의 시간
    [SerializeField] private float fireTime = 0.4f;
    [SerializeField] private float hitTime = 0.3f;
    [SerializeField] private float deadTime = 1f;

    Animator animator;
    Coroutine routine;  // 지금 돌고 있는 행동 코루틴
    bool busy;          // 공격 동작 중인지. 중복 발사를 막는다
    bool dead;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        if (health != null)
            health.OnDamage(OnHit);
    }

    // 원거리 적은 추격하지 않고 제자리에서만 싸운다
    protected override bool IsStationary
    {
        get { return true; }
    }

    // 근접 적과 달리 사각형이 아니라 원형으로 판정한다.
    // 사정거리는 감지 거리를 그대로 쓴다. 보이면 쏜다는 뜻
    protected override bool IsInAttackRange(float xDistance, float yDistance)
    {
        float range = detection.DetectionDistance;

        return xDistance * xDistance + yDistance * yDistance <= range * range;
    }

    // 사망 애니메이션이 끝날 때까지 기다렸다가 사라진다
    protected override float DestroyDelay
    {
        get { return deadTime; }
    }

    protected override void Attack()
    {
        if (busy || dead || Time.time < nextAttackTime)
            return;

        FaceTarget();
        routine = StartCoroutine(ShootRoutine());
    }

    public override void Die()
    {
        if (dead) return;
        dead = true;

        // 조준 중에 죽으면 그 코루틴을 멈춰야 시체가 계속 쏘지 않는다
        if (routine != null)
            StopCoroutine(routine);

        Play(deadState);

        base.Die();
    }

    // 조준부터 발사까지의 한 사이클
    IEnumerator ShootRoutine()
    {
        busy = true;

        Play(aimStartState);
        yield return Wait(aimStartTime);

        Play(aimingState);
        yield return Wait(aimingTime);

        Play(fireState);

        // 발사 모션의 앞부분이 지나간 뒤에 탄이 나가도록 맞춘다
        yield return Wait(fireSpawnDelay);

        int shots = Mathf.Max(1, burstCount);

        for (int i = 0; i < shots; i++)
        {
            FaceTarget();
            Shoot();

            // 마지막 발이면 뒤의 대기 과정을 건너뛴다
            if (i >= shots - 1)
                break;

            yield return Wait(burstInterval);

            // 다음 발을 위해 발사 모션을 처음부터 다시 돌린다
            if (replayFireAnimation)
            {
                Play(fireState);

                if (fireSpawnDelay > 0f)
                    yield return Wait(fireSpawnDelay);
            }
        }

        // 발사 모션의 남은 뒷부분을 기다린다
        yield return Wait(Mathf.Max(0f, fireTime - fireSpawnDelay));

        Play(idleState);
        nextAttackTime = Time.time + attackCooldown;
        busy = false;
        routine = null;
    }

    // 맞았을 때 조준을 끊고 피격 모션을 재생한다
    IEnumerator HitRoutine()
    {
        busy = true;

        Play(hitState);
        yield return new WaitForSeconds(hitTime);

        Play(idleState);

        // 맞은 직후에는 쿨타임을 절반만 줘서 반격이 빨리 들어오게 한다
        nextAttackTime = Time.time + attackCooldown * 0.5f;
        busy = false;
        routine = null;
    }

    // 기다리는 동안에도 계속 플레이어 쪽을 바라보게 하는 대기 함수.
    // 단순 WaitForSeconds를 쓰면 조준 중에 플레이어가 뒤로 돌아가도 몸이 돌지 않는다
    IEnumerator Wait(float time)
    {
        while (time > 0f)
        {
            FaceTarget();
            time -= Time.deltaTime;
            yield return null;
        }
    }

    void OnHit(EntityHealth.Context ctx)
    {
        if (dead || ctx.canceled) return;

        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(HitRoutine());
    }

    // 전환 조건을 무시하고 해당 상태를 처음부터 재생한다
    void Play(string state)
    {
        if (animator != null)
            animator.Play(state, 0, 0f);
    }

    // 실제로 탄환을 만들어 날린다
    void Shoot()
    {
        Transform t = detection.Target;

        if (t == null || projectilePrefab == null) return;

        Vector2 from = firePoint != null ? firePoint.position : transform.position;
        Vector2 to = (Vector2)t.position + aimOffset;
        Vector2 baseDir = to - from;

        // 발사 위치와 목표가 겹쳐 방향이 0이 되면, 바라보는 쪽으로 쏜다
        if (baseDir.sqrMagnitude < 0.0001f)
            baseDir = new Vector2(transform.localScale.x >= 0f ? 1f : -1f, 0f);

        int count = Mathf.Max(1, projectileCount);

        // 전체 퍼짐 각도를 탄 수에 맞춰 균등하게 나눈다.
        // 가운데를 기준으로 좌우 대칭이 되도록 절반만큼 왼쪽에서 시작한다
        float step = count > 1 ? spreadAngle / (count - 1) : 0f;
        float startAngle = count > 1 ? -spreadAngle * 0.5f : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + step * i;

            if (randomSpread > 0f)
                angle += Random.Range(-randomSpread, randomSpread);

            Vector2 dir = RotateVector(baseDir, angle);

            EnemyProjectile p = Instantiate(projectilePrefab, from, Quaternion.identity);
            p.Init(dir, health, projectileDamage);
        }
    }

    // 벡터를 지정한 각도만큼 돌린다
    static Vector2 RotateVector(Vector2 v, float degrees)
    {
        if (Mathf.Approximately(degrees, 0f))
            return v;

        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(
            v.x * cos - v.y * sin,
            v.x * sin + v.y * cos
        );
    }
}
