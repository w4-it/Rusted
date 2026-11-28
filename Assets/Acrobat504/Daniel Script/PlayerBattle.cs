
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct AttackRange
{
    public Vector2 offset, size;
    public bool drawGizmos;
}

public class PlayerBattle : MonoBehaviour
{
    public EntityHealth health;
    public PlayerMovement movement;
    public EntityStat stat;
    public Rigidbody2D rigid;
    public float atkCool;

    public AttackRange defaultAttack;

    [SerializeField] LayerMask enemyMask;
    [SerializeField] float dashPower, dashTime;

    [Header("Dash Invincible / Pierce")]
    [Tooltip("대시 시작부터 무적이 유지되는 시간. 대시 시간보다 짧으면 대시 시간만큼 유지된다.")]
    [SerializeField] float dashInvincibleTime = 0.45f;

    [Tooltip("무적 동안 적 레이어와의 충돌을 무시해서 적을 통과한다.")]
    [SerializeField] bool dashPassThroughEnemy = true;

    [Tooltip("대시로 적을 칠 때 공격력에 곱해지는 배율")]
    [SerializeField] float dashDamageMultiplier = 1f;

    [Tooltip("대시 중 적을 찾는 판정 상자 크기")]
    [SerializeField] Vector2 dashHitSize = new Vector2(1.2f, 1.4f);

    [Tooltip("같은 적을 대시 한 번에 여러 번 때리지 않게 한다.")]
    [SerializeField] bool dashHitOncePerTarget = true;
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

    readonly HashSet<EntityHealth> dashHitList = new HashSet<EntityHealth>();

    public bool IsInvincible
    {
        get { return dashInvincible; }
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

        return Mathf.Max(1, Mathf.RoundToInt(stat.GetResultValue("gaugeSegment")));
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

    void SpawnAfterImage()
    {
        GameObject ghost = new GameObject("AfterImage");
        AfterImage image = ghost.AddComponent<AfterImage>();
        image.Init(playerSprite, afterImageColor, afterImageFadeTime);
    }

    void OnHurt(EntityHealth.Context ctx)
    {
        if (inDash || dashInvincible)
        {
            ctx.canceled = true;
            return;
        }

        if (animater != null)
            animater.Hit();
    }

    void OnDead(EntityHealth.Context ctx)
    {
        if (animater != null)
            animater.Dead();
    }

    void Update()
    {
        RefreshSegments();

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

    public void Dash(Vector2 direction)
    {
        if (inDash)
            return;

        if (!HasSegments(dashSegmentCost))
            return;

        if (direction.y < 0 && movement.OnGround())
            direction = new Vector2(direction.x >= 0 ? 1 : -1, 0);

        movement.SetHovering(false);

        UseSegments(dashSegmentCost);

        StartCoroutine(dash_(direction));
    }

    IEnumerator dash_(Vector2 direction)
    {
        inDash = true;
        dashInvincible = true;

        dashHitList.Clear();
        SetEnemyPassThrough(true);

        float originalGravity = rigid.gravityScale;
        rigid.gravityScale = 0f;

        movement.SetVelocity(direction.normalized * dashPower);

        float elapsed = 0f;
        float nextSpawn = 0f;

        while (elapsed < dashTime)
        {
            if (elapsed >= nextSpawn)
            {
                SpawnAfterImage();
                nextSpawn += afterImageInterval;
            }

            DashHitCheck();

            elapsed += Time.deltaTime;
            yield return null;
        }

        rigid.gravityScale = originalGravity;
        movement.SetVelocity(Vector2.zero);

        inDash = false;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();

        float remain = dashInvincibleTime - elapsed;

        while (remain > 0f)
        {
            remain -= Time.deltaTime;
            yield return null;
        }

        SetEnemyPassThrough(false);

        dashInvincible = false;
        dashHitList.Clear();
    }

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

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage") * dashDamageMultiplier,
                health
            );
        }
    }

    void SetEnemyPassThrough(bool ignore)
    {
        if (!dashPassThroughEnemy)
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
        SetEnemyPassThrough(false);

        dashInvincible = false;
        inDash = false;
    }

    public bool HasSegments(int count)
    {
        return dashGauge >= count * gaugePerSegment;
    }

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

    public bool UseJumpGauge()
    {
        return UseSegments(jumpSegmentCost);
    }

    public bool Attack(Vector2 dir)
    {
        if (atkCool > 0)
            return false;

        atkCool = 0.5f;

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

        Debug.Log("[공격] 중심 " + center + " / 크기 " + size + " / 마스크 " + mask + " / 콜라이더 " + targets.Length + "개");

        if (targets.Length == 0 && mask != ~0)
        {
            foreach (Collider2D c in Physics2D.OverlapBoxAll(center, size, 0f))
                Debug.Log("[공격] 마스크 밖에 있는 것: " + c.name + " (레이어: " + LayerMask.LayerToName(c.gameObject.layer) + ")");
        }

        List<EntityHealth> hitList = new List<EntityHealth>();

        foreach (Collider2D target in targets)
        {
            EntityHealth enemyHealth = target.GetComponentInParent<EntityHealth>();

            if (enemyHealth == null)
            {
                Debug.Log("[공격] EntityHealth 없음: " + target.name);
                continue;
            }

            if (enemyHealth == health || enemyHealth.isDeath)
                continue;

            if (enemyHealth.GetComponent<EntityStat>() == null)
                Debug.LogWarning("[공격] " + enemyHealth.name + " 에 EntityStat 이 없어서 피해가 안 들어감");

            if (hitList.Contains(enemyHealth))
                continue;

            hitList.Add(enemyHealth);

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage"),
                health
            );
        }

        Debug.Log("[공격] 맞춘 적 " + hitList.Count + "명");

        return true;
    }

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

    public void Skill1()
    {
        if (skill1Cool > 0)
            return;

        skill1Cool = skill1CoolTime;
        StartCoroutine(skill1_());
    }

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

    void OnDrawGizmos()
    {
        Draw(defaultAttack);
    }
}
