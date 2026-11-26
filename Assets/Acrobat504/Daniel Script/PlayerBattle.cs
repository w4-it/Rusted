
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
    [SerializeField] float afterImageInterval = 0.03f;
    [SerializeField] float afterImageFadeTime = 0.3f;
    [SerializeField] Color afterImageColor = new Color(0.5f, 0.8f, 1f, 0.6f);

    [SerializeField] float dashGaugeMax = 100f;
    [SerializeField] float dashCost = 50f;
    [SerializeField] float dashChargeRate = 20f;
    [SerializeField] float hoverDrainRate = 15f;

    [SerializeField] DashGaugeDisplay gaugeDisplay;

    public float dashGauge;

    SpriteRenderer playerSprite;

    public bool inDash;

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

        dashGauge = dashGaugeMax;

        if (gaugeDisplay != null)
            gaugeDisplay.SetGauge(dashGauge, dashGaugeMax);

        health.OnDamage(OnHurt);
    }

    void SpawnAfterImage()
    {
        GameObject ghost = new GameObject("AfterImage");
        AfterImage image = ghost.AddComponent<AfterImage>();
        image.Init(playerSprite, afterImageColor, afterImageFadeTime);
    }

    void OnHurt(EntityHealth.Context ctx)
    {
        if (inDash)
            ctx.canceled = true;
    }

    void Update()
    {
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
        else if (!inDash && dashGauge < dashGaugeMax)
        {
            if (gaugeDisplay != null)
                gaugeDisplay.StartRecharge();

            dashGauge = Mathf.Min(
                dashGauge + dashChargeRate * Time.deltaTime,
                dashGaugeMax
            );

            if (dashGauge >= dashGaugeMax && gaugeDisplay != null)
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
            gaugeDisplay.SetGauge(dashGauge, dashGaugeMax);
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

        if (dashGauge < dashCost)
            return;

        if (direction.y < 0 && movement.OnGround())
            direction = new Vector2(direction.x >= 0 ? 1 : -1, 0);

        movement.SetHovering(false);

        dashGauge -= dashCost;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();

        StartCoroutine(dash_(direction));
    }

    IEnumerator dash_(Vector2 direction)
    {
        inDash = true;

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

            elapsed += Time.deltaTime;
            yield return null;
        }

        rigid.gravityScale = originalGravity;
        movement.SetVelocity(Vector2.zero);

        inDash = false;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();
    }

    public bool UseJumpGauge(float cost)
    {
        if (dashGauge < cost)
            return false;

        dashGauge -= cost;

        if (gaugeDisplay != null)
            gaugeDisplay.Show();

        return true;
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

            enemyHealth.GetDamage(
                stat.GetResultValue("attackDamage"),
                health
            );
        }

        return true;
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
