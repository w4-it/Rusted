
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 공격 판정 상자 하나를 인스펙터에서 편집하기 위한 묶음.
// offset 은 플레이어 기준 위치, size 는 상자 크기다.
[System.Serializable]
public struct AttackRange
{
    public Vector2 offset, size;
    public bool drawGizmos;
}

// 플레이어의 전투 전반을 담당한다.
// 공격, 대시, 넉백, 행동 게이지, 이펙트 생성, 사망 처리가 전부 여기에 있다.
// 이동은 PlayerMovement, 입력은 PlayerInput 이 따로 맡는다.
public class PlayerBattle : MonoBehaviour
{
    public EntityHealth health;
    public PlayerMovement movement;
    public EntityStat stat;
    public Rigidbody2D rigid;
    public float atkCool;  // 남은 공격 쿨타임. 0보다 크면 공격할 수 없다

    [Header("Sound")]
    [SerializeField] AudioSource audioSource;

    [Header("Attack Sound")]
    [SerializeField] AudioClip attackSound;
    [SerializeField, Range(0f, 1f)] float attackVolume = 1f;

    [Header("Dash Sound")]
    [SerializeField] AudioClip dashSound;
    [SerializeField, Range(0f, 1f)] float dashVolume = 1f;

    public AttackRange defaultAttack;

    // 적으로 취급할 레이어. 공격 판정과 통과 처리에 쓰인다
    [SerializeField] LayerMask enemyMask;

    [Header("Attack")]
    [Tooltip("공격 1회 쿨타임(초)")]
    [SerializeField] float attackCooldown = 0.5f;

    [Tooltip("공격 중 이동이 막히는 시간(초). 공격 애니메이션 길이에 맞추세요.")]
    [SerializeField] float attackLockTime = 0.25f;

    [Tooltip("공격할 때 바라보는 쪽으로 살짝 돌진하는 속도. 0이면 돌진하지 않는다.")]
    [SerializeField] float attackLungePower = 6f;

    [Tooltip("돌진이 유지되는 시간(초)")]
    [SerializeField] float attackLungeTime = 0.12f;

    [Tooltip("공격에 맞은 적이 밀려나는 세기. 0이면 밀려나지 않는다.")]
    [SerializeField] float attackKnockback = 7f;

    [Tooltip("공격할 때 생성할 이펙트 프리팹")]
    [SerializeField] GameObject attackEffectPrefab;

    [Tooltip("이펙트가 생성될 위치 (공격 방향 기준 오프셋)")]
    [SerializeField] Vector2 attackEffectOffset = new Vector2(1f, 0f);

    [Header("Dash Effect")]
    [Tooltip("대시(돌진)할 때 생성할 이펙트 프리팹")]
    [SerializeField] GameObject dashEffectPrefab;

    [Tooltip("이펙트가 생성될 위치 (대시 방향 기준 오프셋)")]
    [SerializeField] Vector2 dashEffectOffset = new Vector2(-0.5f, 0f);

    [Tooltip("대시 방향에 맞춰 이펙트를 회전시킨다. 끄면 좌우 반전만 한다.")]
    [SerializeField] bool rotateDashEffect = true;

    [Tooltip("이펙트 원본 그림이 오른쪽을 향하고 있으면 체크. 끄면 왼쪽을 향하는 것으로 본다.")]
    [SerializeField] bool dashEffectFacesRight = false;

    [Header("Hurt Knockback")]
    [Tooltip("피격 시 공격받은 방향으로 밀려나는 세기. 0이면 밀려나지 않는다.")]
    [SerializeField] float hurtKnockback = 5f;

    [Tooltip("피격 넉백이 유지되는 시간(초)")]
    [SerializeField] float hurtKnockbackTime = 0.15f;

    [Header("Dash (레이캐스트 순간이동)")]
    [Tooltip("대시로 이동할 최대 거리")]
    [SerializeField] float dashDistance = 4f;

    [Tooltip("지형에 막히는지 검사할 레이어. 비워두면 PlayerMovement 의 바닥 레이어를 대신 쓴다.")]
    [SerializeField] LayerMask dashBlockMask;

    [Tooltip("지형 검사에 쓰는 원 반지름. 플레이어 폭의 절반 정도로 두세요. 0이면 0.3 으로 본다.")]
    [SerializeField] float dashCastRadius = 0.3f;

    [Tooltip("순간이동을 몇 등분해서 이동할지 결정하는 간격. 작을수록 잔상이 촘촘해진다. 0이면 0.5 로 본다.")]
    [SerializeField] float dashStepSize = 0.5f;

    [Header("Dash Invincible / Pierce")]
    [Tooltip("대시 시작부터 무적이 유지되는 시간. 대시 시간보다 짧으면 대시 시간만큼 유지된다.")]
    [SerializeField] float dashInvincibleTime = 0.45f;

    [Tooltip("적 레이어와의 물리 충돌을 항상 무시한다. 적에게 밀리거나 올라타지 않게 된다.")]
    [SerializeField] bool alwaysPassThroughEnemy = true;

    [Tooltip("무적 동안 적 레이어와의 충돌을 무시해서 적을 통과한다.")]
    [SerializeField] bool dashPassThroughEnemy = true;

    [Tooltip("대시로 적을 칠 때 공격력에 곱해지는 배율")]
    [SerializeField] float dashDamageMultiplier = 1f;

    [Tooltip("대시 중 적을 찾는 판정 상자 크기")]
    [SerializeField] Vector2 dashHitSize = new Vector2(1.2f, 1.4f);

    [Tooltip("같은 적을 대시 한 번에 여러 번 때리지 않게 한다.")]
    [SerializeField] bool dashHitOncePerTarget = true;
    // 대시할 때 남는 잔상 설정
    [SerializeField] float afterImageInterval = 0.03f;
    [SerializeField] float afterImageFadeTime = 0.3f;
    [SerializeField] Color afterImageColor = new Color(0.5f, 0.8f, 1f, 0.6f);

    [Header("Action Gauge (칸 게이지)")]
    [Tooltip("칸 1개당 게이지 양. 기본 칸 수는 EntityStat 의 gaugeSegment 스탯이 정한다.")]
    [SerializeField] float gaugePerSegment = 50f;

    [Tooltip("대시 1회에 소모하는 칸 수")]
    [SerializeField, Min(1)] int dashSegmentCost = 1;

    [Tooltip("2단 점프 1회에 소모하는 칸 수")]
    [SerializeField, Min(1)] int jumpSegmentCost = 1;

    [SerializeField] float dashChargeRate = 20f;
    [SerializeField] float hoverDrainRate = 15f;

    [SerializeField] DashGaugeDisplay gaugeDisplay;

    // 현재 게이지 양. 칸이 아니라 연속된 수치로 들고 있다가 칸 단위로 환산해서 쓴다
    public float dashGauge;

    // 지금 쓸 수 있는 최대 칸 수. 파츠로 늘어날 수 있어서 매 프레임 확인한다
    int maxSegments = 1;

    public int MaxSegments
    {
        get { return maxSegments; }
    }

    // 칸 수에 칸당 양을 곱한 전체 게이지 양
    public float MaxGauge
    {
        get { return maxSegments * gaugePerSegment; }
    }

    // 지금 몇 칸이 꽉 차 있는지. 반 칸은 세지 않는다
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

    // 대시 중인지. 이 동안은 입력도 막히고 중력도 꺼진다
    public bool inDash;

    bool dashInvincible;
    bool passThroughActive;
    bool isDead;
    // 시작할 때의 중력값. 대시가 끝나거나 죽었을 때 이 값으로 되돌린다.
    // 코루틴이 중간에 끊겨도 복구할 수 있도록 필드로 보관한다
    float originalGravityScale;

    float attackLockEndTime;
    float lungeEndTime;
    float hurtKnockbackEndTime;

    // 이번 대시에서 이미 때린 적들. 같은 적을 여러 번 때리지 않게 한다
    readonly HashSet<EntityHealth> dashHitList = new HashSet<EntityHealth>();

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

    // 이동이 막혀야 하는 상태인지. PlayerController 가 매 프레임 이 값을 본다
    public bool MovementLocked
    {
        get { return isDead || inDash || IsAttacking || Time.time < hurtKnockbackEndTime; }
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

    // 스탯에서 칸 수를 읽어온다. 최소 1칸은 보장한다
    int ReadMaxSegments()
    {
        if (stat == null)
            return 1;

        return Mathf.Max(1, Mathf.RoundToInt(stat.GetResultValue("gaugeSegment")));
    }

    // 파츠로 칸 수가 바뀌었는지 확인하고 바뀌었으면 반영한다
    void RefreshSegments()
    {
        int current = ReadMaxSegments();

        if (current == maxSegments)
            return;

        int previous = maxSegments;
        maxSegments = current;

        // 칸이 늘어난 만큼은 채워진 상태로 준다. 늘자마자 빈 칸이면 허무하기 때문
        if (current > previous)
            dashGauge += (current - previous) * gaugePerSegment;

        dashGauge = Mathf.Clamp(dashGauge, 0f, MaxGauge);

        if (gaugeDisplay != null)
        {
            gaugeDisplay.SetSegmentCount(maxSegments);
            gaugeDisplay.Show();
        }
    }

    // 지금 모습을 복사한 잔상을 하나 만든다
    void SpawnAfterImage()
    {
        GameObject ghost = new GameObject("AfterImage");
        AfterImage image = ghost.AddComponent<AfterImage>();
        image.Init(playerSprite, afterImageColor, afterImageFadeTime);
    }

    // 맞았을 때 호출된다. 무적이면 여기서 피격 자체를 취소한다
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

    // 맞은 방향으로 밀려나게 한다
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

    // 죽었을 때 호출된다. 진행 중이던 동작을 전부 멈추고 상태를 정리한다
    void OnDead(EntityHealth.Context ctx)
    {
        if (isDead)
            return;

        isDead = true;

        // 대시 등 진행 중인 코루틴을 전부 끊는다.
        // 끊긴 코루틴은 뒷정리 코드를 실행하지 못하므로, 중력은 아래에서 직접 되돌린다
        StopAllCoroutines();

        inDash = false;
        dashInvincible = false;
        attackLockEndTime = 0f;
        lungeEndTime = 0f;

        movement.SetHovering(false);

        if (rigid != null)
        {
            rigid.gravityScale = originalGravityScale;
            rigid.linearVelocity = new Vector2(0f, rigid.linearVelocity.y);
        }

        if (animater != null)
            animater.Dead();
    }

    void Update()
    {
        RefreshSegments();
        UpdateLunge();

        if (movement.IsHovering)
        {
            if (movement.OnGround() || dashGauge <= 0f)
            {
                movement.SetHovering(false);
            }
            else
            {
                dashGauge = Mathf.Max(
                    dashGauge - hoverDrainRate * Time.deltaTime,
                    0f
                );

                if (gaugeDisplay != null)
                    gaugeDisplay.KeepVisible();

                if (dashGauge <= 0f)
                    movement.SetHovering(false);
            }
        }
        else if (!inDash && dashGauge < MaxGauge)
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
            atkCool -= Time.deltaTime * (1 + stat.GetResultValue("atkSpeed") / 100);
        }

        if (skill1Cool > 0)
        {
            skill1Cool -= Time.deltaTime;
        }

        if (gaugeDisplay != null)
            gaugeDisplay.SetGauge(dashGauge, MaxGauge);
    }

    // 공중부양을 켜고 끈다. 게이지가 없거나 땅에 있으면 켜지지 않는다
    public void SetHovering(bool value)
    {
        if (inDash)
            return;

        if (value && (movement.OnGround() || dashGauge <= 0f))
            return;

        movement.SetHovering(value);

        if (value && gaugeDisplay != null)
            gaugeDisplay.Show();
    }

    // 대시를 시작한다. 게이지가 모자라면 아무 일도 일어나지 않는다
    public void Dash(Vector2 direction)
    {
        if (inDash)
            return;

        if (!HasSegments(dashSegmentCost))
            return;

        // 땅에 서서 아래로 대시하면 바닥에 박히므로 좌우 방향으로 바꿔준다
        if (direction.y < 0 && movement.OnGround())
            direction = new Vector2(direction.x >= 0 ? 1 : -1, 0);

        movement.SetHovering(false);

        UseSegments(dashSegmentCost);

        StartCoroutine(dash_(direction));
    }

    // 대시 본체. 속도를 주는 대신 목표 지점까지 위치를 직접 옮긴다.
    // 한 번에 순간이동하면 중간의 적을 놓치므로 여러 번 나눠서 옮기며 판정한다
    IEnumerator dash_(Vector2 direction)
    {
        inDash = true;
        dashInvincible = true;

        // 대시가 실제로 시작될 때만 대시 사운드를 재생한다.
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

        // 거리를 간격으로 나눠 몇 번에 나눠 갈지 정한다
        float distance = Vector2.Distance(start, end);
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / DashStepSize));

        for (int i = 1; i <= steps; i++)
        {
            Vector2 point = Vector2.Lerp(start, end, (float)i / steps);

            // 둘 다 바꿔야 물리와 화면이 같이 따라온다
            rigid.position = point;
            transform.position = point;

            SpawnAfterImage();
            DashHitCheck();

            if (i < steps)
                yield return new WaitForFixedUpdate();
        }

        rigid.linearVelocity = new Vector2(0f, 0f);
        rigid.gravityScale = originalGravityScale;

        inDash = false;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();

        // 대시가 끝나도 잠시 무적을 유지해서 빠져나올 시간을 준다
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

            // 인스펙터에서 비워뒀으면 바닥 판정에 쓰는 레이어를 그대로 가져온다.
            // 여기서 0을 그대로 돌려주면 대시가 벽과 바닥을 전부 통과해버린다
            if (movement != null)
                return movement.GroundMask.value;

            return 0;
        }
    }

    // 대시가 어디까지 갈 수 있는지 미리 쏴 보고 도착점을 정한다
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

        // 벽에 딱 붙으면 끼일 수 있어 반지름의 절반만큼 앞에서 멈춘다
        float safe = Mathf.Max(0f, hit.distance - radius * 0.5f);

        return start + dir * safe;
    }

    // 대시 경로에 있는 적을 찾아 피해를 준다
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
            EntityHealth enemyHealth = target.GetComponentInParent<EntityHealth>();

            if (enemyHealth == null || enemyHealth == health || enemyHealth.isDeath)
                continue;

            if (dashHitOncePerTarget && dashHitList.Contains(enemyHealth))
                continue;

            dashHitList.Add(enemyHealth);

            Vector2 push = (Vector2)enemyHealth.transform.position - (Vector2)transform.position;

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage") * dashDamageMultiplier,
                health,
                push
            );

            Knockback(enemyHealth, push, attackKnockback);
        }
    }

    // 적 레이어와의 물리 충돌을 켜고 끈다.
    // 이게 꺼져 있으면 적과 몸이 부딪혀 밀리고, 적의 접촉 피해도 들어온다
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

            Physics2D.IgnoreLayerCollision(playerLayer, layer, ignore);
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

    // 칸이 그만큼 남아 있는지 확인한다
    public bool HasSegments(int count)
    {
        return dashGauge >= count * gaugePerSegment;
    }

    // 칸을 소모한다. 모자라면 아무것도 쓰지 않고 false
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

    // 2단 점프가 게이지를 쓸 때 PlayerMovement 가 호출한다
    public bool UseJumpGauge()
    {
        return UseSegments(jumpSegmentCost);
    }

    // 공격한다. 실제로 휘둘렀으면 true 를 돌려준다.
    // 입력 쪽에서 이 값을 보고 애니메이션을 재생할지 정한다
    public bool Attack(Vector2 dir)
    {
        if (atkCool > 0 || isDead || inDash)
            return false;

        atkCool = attackCooldown;
        attackLockEndTime = Time.time + attackLockTime;

        // 공격이 정상적으로 실행될 때만 공격 사운드를 재생한다.
        if (audioSource != null && attackSound != null)
            audioSource.PlayOneShot(attackSound, attackVolume);

        StartLunge(dir);
        SpawnAttackEffect(dir);

        Vector2 offset = defaultAttack.offset;
        Vector2 size = defaultAttack.size;

        // 인스펙터에서 판정 상자를 설정하지 않았으면 기본값을 쓴다
        if (size == Vector2.zero)
        {
            offset = new Vector2(1f, 0f);
            size = new Vector2(1.5f, 1.2f);
        }

        // 공격 방향에 맞춰 판정 상자를 좌우로 옮긴다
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
            EntityHealth enemyHealth = target.GetComponentInParent<EntityHealth>();

            if (enemyHealth == null)
                continue;

            if (enemyHealth == health || enemyHealth.isDeath)
                continue;

            if (hitList.Contains(enemyHealth))
                continue;

            hitList.Add(enemyHealth);

            Vector2 push = (Vector2)enemyHealth.transform.position - center;

            // 적과 완전히 겹쳐 있으면 밀어낼 방향이 없으므로 공격 방향으로 민다
            if (push.sqrMagnitude < 0.0001f)
                push = new Vector2(dir.x >= 0f ? 1f : -1f, 0f);

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage"),
                health,
                push
            );

            Knockback(enemyHealth, push, attackKnockback);
        }

        return true;
    }

    // 맞은 대상을 밀어낸다. 적이면 적 쪽 넉백 처리를 거치고, 아니면 속도를 직접 준다
    void Knockback(EntityHealth victim, Vector2 direction, float power)
    {
        if (power <= 0f || victim == null)
            return;

        EnemyController enemy = victim.GetComponent<EnemyController>();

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

    // 공격 돌진이 끝났으면 멈춰 세운다. 안 그러면 계속 미끄러진다
    void UpdateLunge()
    {
        if (inDash || lungeEndTime <= 0f)
            return;

        if (Time.time < lungeEndTime)
            return;

        lungeEndTime = 0f;

        if (rigid != null)
            rigid.linearVelocity = new Vector2(0f, rigid.linearVelocity.y);
    }

    // 공격할 때 바라보는 쪽으로 살짝 돌진시킨다
    void StartLunge(Vector2 dir)
    {
        if (attackLungePower <= 0f || attackLungeTime <= 0f)
            return;

        float sign = dir.x >= 0f ? 1f : -1f;

        rigid.linearVelocity = new Vector2(sign * attackLungePower, rigid.linearVelocity.y);
        lungeEndTime = Time.time + attackLungeTime;
    }

    // 대시 이펙트를 만든다. 대시는 어느 방향으로든 가므로 회전까지 맞춘다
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
            // 오프셋도 대시 방향을 기준으로 돌려서 적용한다.
            // x 는 진행 방향, y 는 그 왼쪽 방향이 된다
            Vector2 side = new Vector2(-dir.y, dir.x);

            spawn = transform.position
                + (Vector3)(dir * dashEffectOffset.x + side * dashEffectOffset.y);

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // 원본이 왼쪽을 향하고 있으면 180도를 더해야 대시 방향과 맞는다.
            // 회전만으로 방향을 맞추기 때문에 좌우 반전은 건드리지 않는다.
            // 둘을 같이 걸면 dir.x 부호가 바뀌는 순간 결과가 뒤집힌다
            if (!dashEffectFacesRight)
                angle += 180f;

            rotation = Quaternion.Euler(0f, 0f, angle);
        }
        else
        {
            float sign = dir.x >= 0f ? 1f : -1f;

            spawn = transform.position
                + new Vector3(dashEffectOffset.x * sign, dashEffectOffset.y, 0f);

            flip = dashEffectFacesRight ? sign : -sign;
        }

        GameObject effect = Instantiate(dashEffectPrefab, spawn, rotation);

        Vector3 scale = effect.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * flip;
        effect.transform.localScale = scale;
    }

    // 공격 이펙트를 만든다. 좌우 공격만 있어서 반전만 하면 된다
    void SpawnAttackEffect(Vector2 dir)
    {
        if (attackEffectPrefab == null)
            return;

        float sign = dir.x >= 0f ? 1f : -1f;

        Vector3 spawn = transform.position
            + new Vector3(attackEffectOffset.x * sign, attackEffectOffset.y, 0f);

        GameObject effect = Instantiate(attackEffectPrefab, spawn, Quaternion.identity);

        // 원본 그림이 왼쪽을 향하므로 부호를 뒤집어야 플레이어와 방향이 맞는다
        Vector3 scale = effect.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * -sign;
        effect.transform.localScale = scale;
    }

    // 공격 판정 상자를 씬 뷰에 잠깐 그려준다. 디버그용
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
        if (skill1Cool > 0)
            return;

        skill1Cool = skill1CoolTime;
        StartCoroutine(skill1_());
    }

    // 버프를 걸었다가 시간이 지나면 정확히 그 버프만 다시 빼낸다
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

    // 씬 뷰에서 공격 범위를 노란 상자로 보여준다
    void OnDrawGizmos()
    {
        Draw(defaultAttack);
    }
}
