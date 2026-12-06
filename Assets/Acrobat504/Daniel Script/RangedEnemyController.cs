using System.Collections;
using UnityEngine;

// 제자리에서 탄환을 쏘는 원거리 적.
// 플레이어가 감지 범위에 들어오면 조준을 시작하고,
// 조준 애니메이션을 한 번 재생한 뒤 발사한다.
// 범위 안에 있는 동안 조준을 유지하며 반복 공격한다.
// 산탄과 연사를 모두 지원한다.
public class RangedEnemyController : EnemyController
{
    [Header("Ranged")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Vector2 aimOffset;
    [SerializeField] private int projectileDamage = 1;

    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shootSound;

    [Header("Multi Shot")]
    [Tooltip("한 번 발사할 때 동시에 나가는 탄환 수")]
    [SerializeField, Min(1)] private int projectileCount = 1;

    [Tooltip("산탄이 퍼지는 전체 각도")]
    [SerializeField, Min(0f)] private float spreadAngle = 0f;

    [Tooltip("탄마다 추가되는 무작위 각도")]
    [SerializeField, Min(0f)] private float randomSpread = 0f;

    [Tooltip("한 번의 공격에서 연속으로 발사하는 횟수")]
    [SerializeField, Min(1)] private int burstCount = 1;

    [Tooltip("연사 간격")]
    [SerializeField, Min(0f)] private float burstInterval = 0.12f;

    [Tooltip("연사할 때 발사 애니메이션을 다시 재생한다.")]
    [SerializeField] private bool replayFireAnimation = true;

    [Header("Animator State")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string aimStartState = "Aim_start";
    [SerializeField] private string aimingState = "Aiming";
    [SerializeField] private string fireState = "Fire";
    [SerializeField] private string hitState = "hit";
    [SerializeField] private string deadState = "dead";

    [Header("Animation Time (sec)")]
    [Tooltip("조준 시작 애니메이션 시간")]
    [SerializeField] private float aimStartTime = 0.4f;

    [Tooltip("첫 발사 전 조준 애니메이션 재생 시간")]
    [SerializeField] private float aimingTime = 0.6f;

    [Tooltip("발사 애니메이션 시작 후 실제 발사까지의 시간")]
    [SerializeField] private float fireSpawnDelay = 0.1f;

    [Tooltip("발사 애니메이션 전체 시간")]
    [SerializeField] private float fireTime = 0.4f;

    [SerializeField] private float hitTime = 0.3f;
    [SerializeField] private float deadTime = 1f;

    private Animator animator;
    private Coroutine routine;

    private bool busy;
    private bool dead;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        if (health != null)
            health.OnDamage(OnHit);
    }

    // 원거리 적은 추격하지 않고 제자리에서만 싸운다.
    protected override bool IsStationary
    {
        get { return true; }
    }

    // 원형 공격 범위 판정.
    protected override bool IsInAttackRange(float xDistance, float yDistance)
    {
        float range = detection.DetectionDistance;

        return xDistance * xDistance + yDistance * yDistance
            <= range * range;
    }

    // 사망 애니메이션 대기 시간.
    protected override float DestroyDelay
    {
        get { return deadTime; }
    }

    // 공격 시작.
    protected override void Attack()
    {
        if (busy || dead || Time.time < nextAttackTime)
            return;

        if (!IsTargetInRange())
            return;

        busy = true;
        routine = StartCoroutine(ShootRoutine());
    }

    // 플레이어가 감지 범위 안에 있는지 확인.
    bool IsTargetInRange()
    {
        Transform target = detection.Target;

        if (target == null)
            return false;

        float range = detection.DetectionDistance;

        Vector2 difference = target.position - transform.position;

        return difference.sqrMagnitude <= range * range;
    }

    // 사망 처리.
    public override void Die()
    {
        if (dead)
            return;

        dead = true;
        busy = true;

        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (animator != null)
            animator.speed = 1f;

        Play(deadState);

        base.Die();
    }

    // 조준 후 반복 공격.
    IEnumerator ShootRoutine()
    {
        // 1. 조준 시작.
        FaceTarget();
        Play(aimStartState);

        yield return WaitWhileInRange(aimStartTime);

        if (!IsTargetInRange())
        {
            FinishRoutine();
            yield break;
        }

        // 2. 조준 유지 애니메이션 재생.
        Play(aimingState);

        // 첫 발사 전에 조준 애니메이션을 한 번 재생한다.
        yield return WaitWhileInRange(aimingTime);

        if (!IsTargetInRange())
        {
            FinishRoutine();
            yield break;
        }

        // 3. 조준 완료 후 반복 공격.
        while (IsTargetInRange() && !dead)
        {
            FaceTarget();

            // 공격 쿨타임 대기.
            while (Time.time < nextAttackTime && IsTargetInRange())
            {
                FaceTarget();
                yield return null;
            }

            if (!IsTargetInRange())
                break;

            // 발사 애니메이션.
            Play(fireState);

            yield return WaitWhileInRange(fireSpawnDelay);

            if (!IsTargetInRange())
                break;

            // 연사 실행.
            int shots = Mathf.Max(1, burstCount);

            for (int i = 0; i < shots; i++)
            {
                if (!IsTargetInRange())
                    break;

                FaceTarget();
                Shoot();

                if (i >= shots - 1)
                    break;

                yield return WaitWhileInRange(burstInterval);

                if (!IsTargetInRange())
                    break;

                // 다음 발사 애니메이션.
                if (replayFireAnimation)
                {
                    Play(fireState);

                    yield return WaitWhileInRange(fireSpawnDelay);

                    if (!IsTargetInRange())
                        break;
                }
            }

            if (!IsTargetInRange())
                break;

            // 발사 애니메이션 마무리.
            yield return WaitWhileInRange(
                Mathf.Max(0f, fireTime - fireSpawnDelay)
            );

            if (!IsTargetInRange())
                break;

            // 다음 공격 시간 설정.
            nextAttackTime = Time.time + attackCooldown;

            // 다시 조준 상태로 복귀.
            Play(aimingState);
        }

        FinishRoutine();
    }

    // 지정된 시간 동안 범위 안에 있는지 확인하며 대기.
    IEnumerator WaitWhileInRange(float time)
    {
        float elapsed = 0f;

        while (elapsed < time && IsTargetInRange() && !dead)
        {
            FaceTarget();

            elapsed += Time.deltaTime;

            yield return null;
        }
    }

    // 공격 종료.
    void FinishRoutine()
    {
        if (dead)
            return;

        Play(idleState);

        busy = false;
        routine = null;
    }

    // 피격 애니메이션.
    IEnumerator HitRoutine()
    {
        busy = true;

        Play(hitState);

        yield return new WaitForSeconds(hitTime);

        if (dead)
            yield break;

        Play(idleState);

        nextAttackTime = Time.time + attackCooldown * 0.5f;

        busy = false;
        routine = null;
    }

    // 피격 이벤트.
    void OnHit(EntityHealth.Context ctx)
    {
        if (dead || ctx.canceled)
            return;

        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        routine = StartCoroutine(HitRoutine());
    }

    // 애니메이션 상태 재생.
    void Play(string state)
    {
        if (animator != null)
        {
            animator.speed = 1f;
            animator.Play(state, 0, 0f);
        }
    }

    // 실제 탄환 발사.
    void Shoot()
    {
        Transform t = detection.Target;

        if (t == null || projectilePrefab == null)
            return;

        // 총소리 재생.
        if (audioSource != null && shootSound != null)
            audioSource.PlayOneShot(shootSound);

        Vector2 from = firePoint != null
            ? firePoint.position
            : transform.position;

        Vector2 to = (Vector2)t.position + aimOffset;

        Vector2 baseDir = to - from;

        // 목표와 발사 위치가 겹치는 경우.
        if (baseDir.sqrMagnitude < 0.0001f)
        {
            baseDir = new Vector2(
                transform.localScale.x >= 0f ? 1f : -1f,
                0f
            );
        }

        int count = Mathf.Max(1, projectileCount);

        // 산탄 각도 계산.
        float step = count > 1
            ? spreadAngle / (count - 1)
            : 0f;

        float startAngle = count > 1
            ? -spreadAngle * 0.5f
            : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + step * i;

            if (randomSpread > 0f)
                angle += Random.Range(-randomSpread, randomSpread);

            Vector2 dir = RotateVector(baseDir, angle);

            EnemyProjectile p = Instantiate(
                projectilePrefab,
                from,
                Quaternion.identity
            );

            p.Init(dir, health, projectileDamage);
        }
    }

    // 벡터 회전.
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