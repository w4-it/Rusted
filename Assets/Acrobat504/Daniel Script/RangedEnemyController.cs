
using System.Collections;
using UnityEngine;

public class RangedEnemyController : EnemyController
{
    [Header("Ranged")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Vector2 aimOffset;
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
    Animator animator;
    Coroutine routine;
    bool busy;
    bool dead;
    

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        if (health != null)
            health.OnDamage(OnHit);
    }

    protected override bool IsStationary
    {
        get { return true; }
    }

    protected override bool IsInAttackRange(float xDistance, float yDistance)
    {
        float range = detection.DetectionDistance;

        return xDistance * xDistance + yDistance * yDistance <= range * range;
    }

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

        if (routine != null)
            StopCoroutine(routine);

        Play(deadState);

        //int i = Random.Range(0, 5);

        
        Jung1_partsDrop.DropEvent(transform);
        

        base.Die();
    }

    IEnumerator ShootRoutine()
    {
        busy = true;

        Play(aimStartState);
        yield return Wait(aimStartTime);

        Play(aimingState);
        yield return Wait(aimingTime);

        Play(fireState);
        yield return Wait(fireSpawnDelay);

        int shots = Mathf.Max(1, burstCount);

        for (int i = 0; i < shots; i++)
        {
            FaceTarget();
            Shoot();

            if (i >= shots - 1)
                break;

            yield return Wait(burstInterval);

            if (replayFireAnimation)
            {
                Play(fireState);

                if (fireSpawnDelay > 0f)
                    yield return Wait(fireSpawnDelay);
            }
        }

        yield return Wait(Mathf.Max(0f, fireTime - fireSpawnDelay));

        Play(idleState);
        nextAttackTime = Time.time + attackCooldown;
        busy = false;
        routine = null;
    }

    IEnumerator HitRoutine()
    {
        busy = true;

        Play(hitState);
        yield return new WaitForSeconds(hitTime);

        Play(idleState);
        nextAttackTime = Time.time + attackCooldown * 0.5f;
        busy = false;
        routine = null;
    }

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

    void Play(string state)
    {
        if (animator != null)
            animator.Play(state, 0, 0f);
    }

    void Shoot()
    {
        Transform t = detection.Target;

        if (t == null || projectilePrefab == null) return;

        Vector2 from = firePoint != null ? firePoint.position : transform.position;
        Vector2 to = (Vector2)t.position + aimOffset;
        Vector2 baseDir = to - from;

        if (baseDir.sqrMagnitude < 0.0001f)
            baseDir = new Vector2(transform.localScale.x >= 0f ? 1f : -1f, 0f);

        int count = Mathf.Max(1, projectileCount);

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
