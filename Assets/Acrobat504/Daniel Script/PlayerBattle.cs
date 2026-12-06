
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 공격 판정 상자
[System.Serializable]
public struct AttackRange
{
    public Vector2 offset, size;
    public bool drawGizmos;
}

// 플레이어의 전투 전반 담당
public class PlayerBattle : MonoBehaviour
{
    public EntityHealth health;
    public PlayerMovement movement;
    public EntityStat stat;
    public Rigidbody2D rigid;
    public float atkCool;

    [Header("Sound")]
    [SerializeField] AudioSource audioSource;

    [Header("Attack Sound")]
    [SerializeField] AudioClip attackSound;
    [SerializeField, Range(0f, 1f)] float attackVolume = 1f;

    [Header("Dash Sound")]
    [SerializeField] AudioClip dashSound;
    [SerializeField, Range(0f, 1f)] float dashVolume = 1f;

    public AttackRange defaultAttack;

    [SerializeField] LayerMask enemyMask;

    [Header("Attack")]
    [SerializeField] float attackCooldown = 0.5f;
    [SerializeField] float attackLockTime = 0.25f;
    [SerializeField] float attackLungePower = 6f;
    [SerializeField] float attackLungeTime = 0.12f;
    [SerializeField] float attackKnockback = 7f;
    [SerializeField] GameObject attackEffectPrefab;
    [SerializeField] Vector2 attackEffectOffset = new Vector2(1f, 0f);

    [Header("Dash Effect")]
    [SerializeField] GameObject dashEffectPrefab;
    [SerializeField] Vector2 dashEffectOffset = new Vector2(-0.5f, 0f);
    [SerializeField] bool rotateDashEffect = true;
    [SerializeField] bool dashEffectFacesRight = false;

    [Header("Hurt Knockback")]
    [SerializeField] float hurtKnockback = 5f;
    [SerializeField] float hurtKnockbackTime = 0.15f;

    [Header("Dash (레이캐스트 순간이동)")]
    [SerializeField] float dashDistance = 4f;
    [SerializeField] float dashSpeed = 30f;
    [SerializeField] LayerMask dashBlockMask;
    [SerializeField] float dashCastRadius = 0.3f;
    [SerializeField] float dashStepSize = 0.5f;

    [Header("Dash Invincible / Pierce")]
    [SerializeField] float dashInvincibleTime = 0.45f;
    [SerializeField] bool alwaysPassThroughEnemy = true;
    [SerializeField] bool dashPassThroughEnemy = true;
    [SerializeField] float dashDamageMultiplier = 1f;
    [SerializeField] Vector2 dashHitSize = new Vector2(1.2f, 1.4f);
    [SerializeField] bool dashHitOncePerTarget = true;

    [Header("Dash After Image")]
    [SerializeField] float afterImageInterval = 0.03f;
    [SerializeField] float afterImageFadeTime = 0.3f;

    // 잔상 색상: 기본 완전 불투명
    [SerializeField]
    Color afterImageColor =
        new Color(0.22f, 0.91f, 0.91f, 1f);

    // 단색 전용 머티리얼
    [SerializeField] Material afterImageMaterial;

    [Header("Action Gauge (칸 게이지)")]
    [SerializeField] float gaugePerSegment = 50f;
    [SerializeField, Min(1)] int dashSegmentCost = 1;
    [SerializeField, Min(1)] int jumpSegmentCost = 1;

    [SerializeField] float dashChargeRate = 20f;
    [SerializeField] float hoverDrainRate = 15f;

    [SerializeField] DashGaugeDisplay gaugeDisplay;

    public float dashGauge;

    int maxSegments = 1;

    public int MaxSegments
    {
        get { return maxSegments; }
    }

    public float MaxGauge
    {
        get { return maxSegments * gaugePerSegment; }
    }

    public int FilledSegments
    {
        get { return Mathf.FloorToInt(dashGauge / gaugePerSegment); }
    }

    public int JumpSegmentCost
    {
        get { return jumpSegmentCost; }
    }

    SpriteRenderer playerSprite;
    PlayerAnimater animater;

    public bool inDash;

    bool dashInvincible;
    bool passThroughActive;
    bool isDead;

    float originalGravityScale;

    float attackLockEndTime;
    float lungeEndTime;
    float hurtKnockbackEndTime;

    readonly HashSet<EntityHealth> dashHitList =
        new HashSet<EntityHealth>();

    public bool IsInvincible
    {
        get { return dashInvincible; }
    }

    public bool IsDead
    {
        get { return isDead; }
    }

    public bool IsAttacking
    {
        get { return Time.time < attackLockEndTime; }
    }

    public bool MovementLocked
    {
        get
        {
            return isDead || inDash || IsAttacking ||
                   Time.time < hurtKnockbackEndTime;
        }
    }

    public float skill1Cool;
    public float skill1Duration = 5f;
    public float skill1CoolTime = 10f;

    void Start()
    {
        health = GetComponent<EntityHealth>();
        stat = GetComponent<EntityStat>();
        movement = GetComponent<PlayerMovement>();
        rigid = GetComponent<Rigidbody2D>();
        playerSprite = GetComponentInChildren<SpriteRenderer>();
        animater = GetComponent<PlayerAnimater>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        originalGravityScale = rigid.gravityScale;

        if (alwaysPassThroughEnemy)
            SetEnemyPassThrough(true);

        maxSegments = ReadMaxSegments();
        dashGauge = MaxGauge;

        if (gaugeDisplay != null)
        {
            gaugeDisplay.SetSegmentCount(maxSegments);
            gaugeDisplay.SetGauge(dashGauge, MaxGauge);
        }

        health.OnDamage(OnHurt);
        health.OnDeath(OnDead);
    }

    int ReadMaxSegments()
    {
        if (stat == null)
            return 1;

        return Mathf.Max(
            1,
            Mathf.RoundToInt(stat.GetResultValue("gaugeSegment"))
        );
    }

    void RefreshSegments()
    {
        int current = ReadMaxSegments();

        if (current == maxSegments)
            return;

        int previous = maxSegments;
        maxSegments = current;

        if (current > previous)
            dashGauge += (current - previous) * gaugePerSegment;

        dashGauge = Mathf.Clamp(dashGauge, 0f, MaxGauge);

        if (gaugeDisplay != null)
        {
            gaugeDisplay.SetSegmentCount(maxSegments);
            gaugeDisplay.Show();
        }
    }

    // 대시 잔상 생성
    void SpawnAfterImage()
    {
        if (playerSprite == null)
            return;

        if (afterImageMaterial == null)
            return;

        GameObject ghost = new GameObject("AfterImage");

        AfterImage image = ghost.AddComponent<AfterImage>();

        image.Init(
            playerSprite,
            afterImageColor,
            afterImageFadeTime,
            afterImageMaterial
        );
    }

    void OnHurt(EntityHealth.Context ctx)
    {
        if (inDash || dashInvincible || isDead)
        {
            ctx.canceled = true;
            return;
        }

        if (animater != null)
            animater.Hit();

        ApplyHurtKnockback(ctx.hitDirection);
    }

    void ApplyHurtKnockback(Vector2 direction)
    {
        if (hurtKnockback <= 0f || rigid == null)
            return;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction = direction.normalized;

        rigid.linearVelocity = new Vector2(
            direction.x * hurtKnockback,
            rigid.linearVelocity.y
        );

        hurtKnockbackEndTime = Time.time + hurtKnockbackTime;
        lungeEndTime = hurtKnockbackEndTime;
    }

    // 사망 처리
    void OnDead(EntityHealth.Context ctx)
    {
        if (isDead)
            return;

        isDead = true;

        StopAllCoroutines();

        inDash = false;
        dashInvincible = false;

        attackLockEndTime = 0f;
        lungeEndTime = 0f;
        hurtKnockbackEndTime = 0f;

        if (rigid != null)
        {
            rigid.gravityScale = originalGravityScale;
            rigid.linearVelocity = new Vector2(
                0f,
                rigid.linearVelocity.y
            );
        }

        if (animater != null)
            animater.Dead();
    }

    // 부활 처리
    public void Revive()
    {
        isDead = false;

        inDash = false;
        dashInvincible = false;

        attackLockEndTime = 0f;
        lungeEndTime = 0f;
        hurtKnockbackEndTime = 0f;

        atkCool = 0f;

        dashHitList.Clear();

        if (rigid != null)
        {
            rigid.linearVelocity = Vector2.zero;
            rigid.gravityScale = originalGravityScale;
        }

        dashGauge = MaxGauge;

        if (gaugeDisplay != null)
        {
            gaugeDisplay.SetSegmentCount(maxSegments);
            gaugeDisplay.SetGauge(dashGauge, MaxGauge);
            gaugeDisplay.Show();
            gaugeDisplay.FullCharge();
        }

        SetEnemyPassThrough(alwaysPassThroughEnemy);

        Debug.Log("PlayerBattle 부활 완료");
    }

    void Update()
    {
        RefreshSegments();
        UpdateLunge();

        if (!inDash && dashGauge < MaxGauge)
        {
            if (gaugeDisplay != null)
                gaugeDisplay.StartRecharge();

            dashGauge = Mathf.Min(
                dashGauge + dashChargeRate * Time.deltaTime,
                MaxGauge
            );

            if (dashGauge >= MaxGauge && gaugeDisplay != null)
                gaugeDisplay.FullCharge();
        }

        if (atkCool > 0)
        {
            atkCool -= Time.deltaTime *
                (1 + stat.GetResultValue("atkSpeed") / 100);
        }

        if (skill1Cool > 0)
        {
            skill1Cool -= Time.deltaTime;
        }

        if (gaugeDisplay != null)
            gaugeDisplay.SetGauge(dashGauge, MaxGauge);
    }

    // 공중부양
    public void SetHovering(bool value)
    {
        if (inDash)
            return;

        if (value && (movement.OnGround() || dashGauge <= 0f))
            return;

        if (value && gaugeDisplay != null)
            gaugeDisplay.Show();
    }

    // 대시 시작
    public void Dash(Vector2 direction)
    {
        if (isDead || inDash)
            return;

        if (!HasSegments(dashSegmentCost))
            return;

        if (direction.y < 0 && movement.OnGround())
            direction = new Vector2(
                direction.x >= 0 ? 1 : -1,
                0
            );

        UseSegments(dashSegmentCost);

        StartCoroutine(dash_(direction));
    }

    // 대시 본체
    IEnumerator dash_(Vector2 direction)
    {
        inDash = true;
        dashInvincible = true;

        if (audioSource != null && dashSound != null)
            audioSource.PlayOneShot(dashSound, dashVolume);

        dashHitList.Clear();
        SetEnemyPassThrough(true);

        rigid.gravityScale = 0f;
        rigid.linearVelocity = Vector2.zero;

        lungeEndTime = 0f;

        Vector2 start = rigid.position;
        Vector2 dir = direction.normalized;
        Vector2 end = FindDashEnd(start, dir);

        SpawnDashEffect(dir);

        float distance = Vector2.Distance(start, end);
        float traveled = 0f;

        while (traveled < distance)
        {
            traveled = Mathf.Min(
                traveled + dashSpeed * Time.fixedDeltaTime,
                distance
            );

            Vector2 point = Vector2.Lerp(
                start,
                end,
                traveled / distance
            );

            rigid.position = point;
            transform.position = point;

            // 대시 중에만 잔상 생성
            SpawnAfterImage();

            DashHitCheck();

            yield return new WaitForFixedUpdate();
        }

        rigid.linearVelocity = Vector2.zero;
        rigid.gravityScale = originalGravityScale;

        inDash = false;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();

        float remain = dashInvincibleTime;

        while (remain > 0f)
        {
            remain -= Time.deltaTime;
            yield return null;
        }

        SetEnemyPassThrough(false);

        dashInvincible = false;
        dashHitList.Clear();
    }

    float DashCastRadius
    {
        get { return dashCastRadius > 0f ? dashCastRadius : 0.3f; }
    }

    float DashStepSize
    {
        get { return dashStepSize > 0f ? dashStepSize : 0.5f; }
    }

    int DashBlockMask
    {
        get
        {
            if (dashBlockMask.value != 0)
                return dashBlockMask.value;

            return 0;
        }
    }

    // 대시 도착점 계산
    Vector2 FindDashEnd(Vector2 start, Vector2 dir)
    {
        float distance = dashDistance;
        int mask = DashBlockMask;

        if (mask == 0)
            return start + dir * distance;

        float radius = DashCastRadius;

        RaycastHit2D hit = Physics2D.CircleCast(
            start,
            radius,
            dir,
            distance,
            mask
        );

        if (hit.collider == null)
            return start + dir * distance;

        float safe = Mathf.Max(
            0f,
            hit.distance - radius * 0.5f
        );

        return start + dir * safe;
    }

    // 대시 경로에 있는 적에게 피해
    void DashHitCheck()
    {
        int mask = enemyMask.value == 0 ? ~0 : enemyMask.value;

        Collider2D[] targets = Physics2D.OverlapBoxAll(
            transform.position,
            dashHitSize,
            0f,
            mask
        );

        foreach (Collider2D target in targets)
        {
            EntityHealth enemyHealth =
                target.GetComponentInParent<EntityHealth>();

            if (enemyHealth == null ||
                enemyHealth == health ||
                enemyHealth.isDeath)
                continue;

            if (dashHitOncePerTarget &&
                dashHitList.Contains(enemyHealth))
                continue;

            dashHitList.Add(enemyHealth);

            Vector2 push =
                (Vector2)enemyHealth.transform.position -
                (Vector2)transform.position;

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage") *
                dashDamageMultiplier,
                health,
                push
            );

            Knockback(enemyHealth, push, attackKnockback);
        }
    }

    // 적 레이어와의 물리 충돌 설정
    void SetEnemyPassThrough(bool ignore)
    {
        if (alwaysPassThroughEnemy)
            ignore = true;
        else if (!dashPassThroughEnemy)
            return;

        if (passThroughActive == ignore)
            return;

        int mask = enemyMask.value;

        if (mask == 0)
            return;

        int playerLayer = gameObject.layer;

        for (int layer = 0; layer < 32; layer++)
        {
            if ((mask & (1 << layer)) == 0)
                continue;

            Physics2D.IgnoreLayerCollision(
                playerLayer,
                layer,
                ignore
            );
        }

        passThroughActive = ignore;
    }

    void OnDisable()
    {
        if (!alwaysPassThroughEnemy)
            SetEnemyPassThrough(false);

        dashInvincible = false;
        inDash = false;
    }

    // 게이지 확인
    public bool HasSegments(int count)
    {
        return dashGauge >= count * gaugePerSegment;
    }

    // 게이지 소모
    public bool UseSegments(int count)
    {
        float cost = count * gaugePerSegment;

        if (dashGauge < cost)
            return false;

        dashGauge -= cost;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();

        return true;
    }

    // 2단 점프 게이지 사용
    public bool UseJumpGauge()
    {
        return UseSegments(jumpSegmentCost);
    }

    // 공격
    public bool Attack(Vector2 dir)
    {
        if (atkCool > 0 || isDead || inDash)
            return false;

        atkCool = attackCooldown;
        attackLockEndTime = Time.time + attackLockTime;

        if (audioSource != null && attackSound != null)
            audioSource.PlayOneShot(attackSound, attackVolume);

        StartLunge(dir);
        SpawnAttackEffect(dir);

        Vector2 offset = defaultAttack.offset;
        Vector2 size = defaultAttack.size;

        if (size == Vector2.zero)
        {
            offset = new Vector2(1f, 0f);
            size = new Vector2(1.5f, 1.2f);
        }

        offset.x *= dir.x >= 0 ? 1 : -1;

        int mask = enemyMask.value == 0 ? ~0 : enemyMask.value;

        Collider2D[] targets = Physics2D.OverlapBoxAll(
            (Vector2)transform.position + offset,
            size,
            0f,
            mask
        );

        Vector2 center = (Vector2)transform.position + offset;
        DrawBox(center, size);

        List<EntityHealth> hitList = new List<EntityHealth>();

        foreach (Collider2D target in targets)
        {
            EntityHealth enemyHealth =
                target.GetComponentInParent<EntityHealth>();

            if (enemyHealth == null)
                continue;

            if (enemyHealth == health || enemyHealth.isDeath)
                continue;

            if (hitList.Contains(enemyHealth))
                continue;

            hitList.Add(enemyHealth);

            Vector2 push =
                (Vector2)enemyHealth.transform.position - center;

            if (push.sqrMagnitude < 0.0001f)
                push = new Vector2(
                    dir.x >= 0f ? 1f : -1f,
                    0f
                );

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage"),
                health,
                push
            );

            Knockback(enemyHealth, push, attackKnockback);
        }

        return true;
    }

    // 맞은 대상을 밀어낸다.
    void Knockback(EntityHealth victim, Vector2 direction, float power)
    {
        if (power <= 0f || victim == null)
            return;

        EnemyController enemy =
            victim.GetComponent<EnemyController>();

        if (enemy != null)
        {
            enemy.ApplyKnockback(direction, power);
            return;
        }

        Rigidbody2D body = victim.GetComponent<Rigidbody2D>();

        if (body != null && direction.sqrMagnitude > 0.0001f)
        {
            direction = direction.normalized;

            body.linearVelocity = new Vector2(
                direction.x * power,
                body.linearVelocity.y
            );
        }
    }

    // 공격 돌진이 끝났으면 멈춘다.
    void UpdateLunge()
    {
        if (inDash || lungeEndTime <= 0f)
            return;

        if (Time.time < lungeEndTime)
            return;

        lungeEndTime = 0f;

        if (rigid != null)
        {
            rigid.linearVelocity = new Vector2(
                0f,
                rigid.linearVelocity.y
            );
        }
    }

    // 공격할 때 바라보는 쪽으로 돌진
    void StartLunge(Vector2 dir)
    {
        if (attackLungePower <= 0f || attackLungeTime <= 0f)
            return;

        float sign = dir.x >= 0f ? 1f : -1f;

        rigid.linearVelocity = new Vector2(
            sign * attackLungePower,
            rigid.linearVelocity.y
        );

        lungeEndTime = Time.time + attackLungeTime;
    }

    // 대시 이펙트 생성
    void SpawnDashEffect(Vector2 dir)
    {
        if (dashEffectPrefab == null)
            return;

        if (dir.sqrMagnitude < 0.0001f)
            dir = Vector2.right;

        dir = dir.normalized;

        Vector3 spawn;
        Quaternion rotation = Quaternion.identity;
        float flip = 1f;

        if (rotateDashEffect)
        {
            Vector2 side = new Vector2(-dir.y, dir.x);

            spawn = transform.position +
                (Vector3)(
                    dir * dashEffectOffset.x +
                    side * dashEffectOffset.y
                );

            float angle = Mathf.Atan2(dir.y, dir.x) *
                Mathf.Rad2Deg;

            if (!dashEffectFacesRight)
                angle += 180f;

            rotation = Quaternion.Euler(0f, 0f, angle);
        }
        else
        {
            float sign = dir.x >= 0f ? 1f : -1f;

            spawn = transform.position +
                new Vector3(
                    dashEffectOffset.x * sign,
                    dashEffectOffset.y,
                    0f
                );

            flip = dashEffectFacesRight ? sign : -sign;
        }

        GameObject effect = Instantiate(
            dashEffectPrefab,
            spawn,
            rotation
        );

        Vector3 scale = effect.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * flip;
        effect.transform.localScale = scale;
    }

    // 공격 이펙트 생성
    void SpawnAttackEffect(Vector2 dir)
    {
        if (attackEffectPrefab == null)
            return;

        float sign = dir.x >= 0f ? 1f : -1f;

        Vector3 spawn = transform.position +
            new Vector3(
                attackEffectOffset.x * sign,
                attackEffectOffset.y,
                0f
            );

        GameObject effect = Instantiate(
            attackEffectPrefab,
            spawn,
            Quaternion.identity
        );

        Vector3 scale = effect.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * -sign;
        effect.transform.localScale = scale;
    }

    // 공격 판정 상자 디버그 표시
    void DrawBox(Vector2 c, Vector2 s)
    {
        Vector2 h = s / 2;

        Vector2 a = c + new Vector2(-h.x, -h.y);
        Vector2 b = c + new Vector2(h.x, -h.y);
        Vector2 d = c + new Vector2(h.x, h.y);
        Vector2 e = c + new Vector2(-h.x, h.y);

        Debug.DrawLine(a, b, Color.red, 1f);
        Debug.DrawLine(b, d, Color.red, 1f);
        Debug.DrawLine(d, e, Color.red, 1f);
        Debug.DrawLine(e, a, Color.red, 1f);
    }

    // 일정 시간 공격력과 공격 속도를 올리는 스킬
    public void Skill1()
    {
        if (skill1Cool > 0 || isDead)
            return;

        skill1Cool = skill1CoolTime;
        StartCoroutine(skill1_());
    }

    // 버프 코루틴
    IEnumerator skill1_()
    {
        var atkBuf = new EntityStat.Buf
        {
            key = "attackDamage",
            mathType = MathType.Increase,
            value = 50
        };

        var atkSpeedBuf = new EntityStat.Buf
        {
            key = "atkSpeed",
            mathType = MathType.Add,
            value = 50
        };

        stat.bufs.Add(atkBuf);
        stat.bufs.Add(atkSpeedBuf);

        stat.Calc("attackDamage");
        stat.Calc("atkSpeed");

        yield return new WaitForSeconds(skill1Duration);

        stat.bufs.Remove(atkBuf);
        stat.bufs.Remove(atkSpeedBuf);

        stat.Calc("attackDamage");
        stat.Calc("atkSpeed");
    }

    void Draw(AttackRange range)
    {
        if (!range.drawGizmos)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            (Vector2)transform.position + range.offset,
            range.size
        );
    }

    // 씬 뷰에서 공격 범위를 노란 상자로 보여준다.
    void OnDrawGizmos()
    {
        Draw(defaultAttack);
    }
}
