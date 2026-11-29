
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rigid;
    private EntityStat stat;

    public float jumpPower = 12f;

    [SerializeField] private int maxJumpCount = 2;
    private int currentJumpCount = 0;

    [SerializeField] private LayerMask groundMask_;
    [SerializeField] private float groundDist_ = 0.5f;

    private float originalGravityScale;
    private bool isHovering;

    public bool IsHovering => isHovering;

    void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        stat = GetComponent<EntityStat>();
        originalGravityScale = rigid.gravityScale;
    }

    void FixedUpdate()
    {
        if (isHovering)
        {
            if (OnGround())
            {
                SetHovering(false);
            }
            else
            {
                rigid.gravityScale = 0f;
                rigid.linearVelocity = new Vector2(rigid.linearVelocity.x, 0f);
            }
        }

        if (OnGround() && rigid.linearVelocity.y <= 0.01f)
        {
            currentJumpCount = 0;
        }
    }

    public void SetHovering(bool value)
    {
        if (value && (OnGround() || isHovering))
            return;

        isHovering = value;

        if (isHovering)
        {
            rigid.gravityScale = 0f;
            rigid.linearVelocity = new Vector2(rigid.linearVelocity.x, 0f);
        }
        else
        {
            rigid.gravityScale = originalGravityScale;
        }
    }

    public void Move(Vector2 axis)
    {
        float moveSpeed = stat.GetResultValue("moveSpeed");
        transform.Translate(axis.normalized * moveSpeed * Time.deltaTime);
    }

    public void SetVelocity(Vector2 dir)
    {
        rigid.linearVelocity = dir;
    }

    public bool OnGround()
    {
        Vector2 center = transform.position + Vector3.down * groundDist_ * 0.5f;
        Vector2 size = new Vector2(0.3f, groundDist_);

        Collider2D[] cast = Physics2D.OverlapBoxAll(
            center,
            size,
            0f,
            groundMask_
        );

        return cast.Length > 0;
    }

    public bool Jump()
    {
        if (OnGround() && rigid.linearVelocity.y <= 0.01f)
        {
            currentJumpCount = 0;
        }

        if (currentJumpCount >= maxJumpCount)
            return false;

        if (currentJumpCount > 0)
        {
            PlayerBattle battle = GetComponent<PlayerBattle>();

            if (battle != null && !battle.UseJumpGauge())
                return false;
        }

        SetHovering(false);

        rigid.linearVelocity = new Vector2(
            rigid.linearVelocity.x,
            jumpPower
        );

        currentJumpCount++;

        return true;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawCube(
            transform.position + Vector3.down * groundDist_ * 0.5f,
            new Vector3(0.3f, groundDist_)
        );
    }
}
