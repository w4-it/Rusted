
using System.Collections;
using UnityEngine;

// 제자리에서 탄환을 쏘는 원거리 적.
// 플레이어를 한 번 발견하고 공격 대상으로 고정하면
// 감지 범위를 벗어나도 계속 조준하고 발사한다.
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
    [SerializeField] private float aimStartTime = 0.4f;
    [SerializeField] private float aimingTime = 0.6f;
    [SerializeField] private float fireSpawnDelay = 0.1f;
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

    // 원거리 적은 제자리에서 싸운다.
    protected override bool IsStationary
    {
        get { return true; }
    }

    // 공격 범위 판정은 기존 원형 범위 유지.
    // 최초 타깃 고정에만 사용된다.
    protected override bool IsInAttackRange(
        float xDistance,
        float yDistance)
    {
        float range = detection.DetectionDistance;

        return xDistance * xDistance + yDistance * yDistance
            <= range * range;
    }

    protected override float DestroyDelay
    {
        get { return deadTime; }
    }

    // 공격 시작.
    protected override void Attack()
    {
        if (busy || dead || Time.time < nextAttackTime)
            return;

        if (CurrentTarget == null)
            return;

        busy = true;
        routine = StartCoroutine(ShootRoutine());
    }

    // 타깃이 존재하는지 확인.
    // 감지 범위와 관계없이 계속 공격한다.
    private bool HasTarget()
    {
        return CurrentTarget != null;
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

        yield return WaitWhileTargetExists(aimStartTime);

        if (!HasTarget())
        {
            FinishRoutine();
            yield break;
        }

        // 2. 조준 유지.
        Play(aimingState);

        yield return WaitWhileTargetExists(aimingTime);

        if (!HasTarget())
        {
            FinishRoutine();
            yield break;
        }

        // 3. 반복 공격.
        while (HasTarget() && !dead)
        {
            FaceTarget();

            // 공격 쿨타임 대기.
            while (Time.time < nextAttackTime && HasTarget())
            {
                FaceTarget();
                yield return null;
            }

            if (!HasTarget())
                break;

            // 발사 애니메이션.
            Play(fireState);

            yield return WaitWhileTargetExists(fireSpawnDelay);

            if (!HasTarget())
                break;

            // 연사 실행.
            int shots = Mathf.Max(1, burstCount);

            for (int i = 0; i < shots; i++)
            {
                if (!HasTarget())
                    break;

                FaceTarget();
                Shoot();

                if (i >= shots - 1)
                    break;

                yield return WaitWhileTargetExists(burstInterval);

                if (!HasTarget())
                    break;

                // 다음 발사 애니메이션.
                if (replayFireAnimation)
                {
                    Play(fireState);

                    yield return WaitWhileTargetExists(fireSpawnDelay);

                    if (!HasTarget())
                        break;
                }
            }

            if (!HasTarget())
                break;

            // 발사 애니메이션 마무리.
            yield return WaitWhileTargetExists(
                Mathf.Max(0f, fireTime - fireSpawnDelay)
            );

            if (!HasTarget())
                break;

            // 다음 공격 시간 설정.
            nextAttackTime = Time.time + attackCooldown;

            // 조준 상태로 복귀.
            Play(aimingState);
        }

        FinishRoutine();
    }

    // 지정된 시간 동안 타깃이 존재하는지 확인하며 대기.
    IEnumerator WaitWhileTargetExists(float time)
    {
        float elapsed = 0f;

        while (elapsed < time && HasTarget() && !dead)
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
        Transform t = CurrentTarget;

        if (t == null || projectilePrefab == null)
            return;

        // 총소리.
        if (audioSource != null && shootSound != null)
            audioSource.PlayOneShot(shootSound);

        Vector2 from = firePoint != null
            ? firePoint.position
            : transform.position;

        Vector2 to = (Vector2)t.position + aimOffset;

        Vector2 baseDir = to - from;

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
            {
                angle += Random.Range(
                    -randomSpread,
                    randomSpread
                );
            }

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
