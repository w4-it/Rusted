
using UnityEngine;

// 플레이어의 이동, 점프, 공중부양(호버링), 접지 판정을 담당한다.
// 좌우 이동은 Transform을 직접 옮기고, 점프와 중력은 Rigidbody2D에 맡긴다.
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rigid;
    private EntityStat stat;

    // 점프할 때 위로 주는 힘
    public float jumpPower = 12f;

    // 공중에서 가능한 최대 점프 횟수. 2면 이단 점프까지 된다
    [SerializeField] private int maxJumpCount = 2;
    private int currentJumpCount = 0;

    [SerializeField] private LayerMask groundMask_;    // 땅으로 취급할 레이어
    [SerializeField] private float groundDist_ = 0.5f; // 발밑으로 얼마나 검사할지

    // 호버링을 풀 때 되돌릴 원래 중력 배율. Awake에서 한 번만 기록한다
    private float originalGravityScale;
    private bool isHovering;

    public bool IsHovering => isHovering;

    // 대시가 지형에 막히는 판정에서 같은 레이어를 쓰도록 꺼내준다
    public LayerMask GroundMask => groundMask_;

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
            // 땅에 닿으면 호버링은 의미가 없으므로 자동으로 해제한다
            if (OnGround())
            {
                SetHovering(false);
            }
            else
            {
                // 중력을 끄고 세로 속도를 0으로 눌러 공중에 머물게 한다
                rigid.gravityScale = 0f;
                rigid.linearVelocity = new Vector2(rigid.linearVelocity.x, 0f);
            }
        }

        // 땅에 닿아 있고 떨어지는 중이 아니면 점프 횟수를 복구한다.
        // 속도 조건이 없으면 점프 직후에도 횟수가 초기화되어 무한 점프가 된다
        if (OnGround() && rigid.linearVelocity.y <= 0.01f)
        {
            currentJumpCount = 0;
        }
    }

    // 호버링을 켜고 끈다
    public void SetHovering(bool value)
    {
        // 땅에 있거나 이미 호버링 중이면 새로 켜지 않는다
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
            // 끌 때는 반드시 중력을 되돌려야 한다. 안 그러면 공중에 뜬 채로 멈춘다
            rigid.gravityScale = originalGravityScale;
        }
    }

    // 좌우로 이동시킨다. 물리 힘이 아니라 위치를 직접 옮기는 방식
    public void Move(Vector2 axis)
    {
        float moveSpeed = stat.GetResultValue("moveSpeed");
        transform.Translate(axis.normalized * moveSpeed * Time.deltaTime);
    }

    // 속도를 직접 지정한다. 넉백 등 외부에서 밀어낼 때 쓴다
    public void SetVelocity(Vector2 dir)
    {
        rigid.linearVelocity = dir;
    }

    // 발밑에 땅이 있는지 상자 모양으로 검사한다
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

    // 점프를 시도한다. 실제로 뛰었으면 true를 돌려준다
    public bool Jump()
    {
        // 땅에 서 있으면 횟수를 먼저 초기화한다
        if (OnGround() && rigid.linearVelocity.y <= 0.01f)
        {
            currentJumpCount = 0;
        }

        // 남은 점프 횟수가 없으면 실패
        if (currentJumpCount >= maxJumpCount)
            return false;

        // 두 번째 점프부터는 게이지를 소모한다. 게이지가 없으면 점프하지 못한다
        if (currentJumpCount > 0)
        {
            PlayerBattle battle = GetComponent<PlayerBattle>();

            if (battle != null && !battle.UseJumpGauge())
                return false;
        }

        // 호버링 중이면 풀어야 중력이 돌아와 점프가 정상 동작한다
        SetHovering(false);

        rigid.linearVelocity = new Vector2(
            rigid.linearVelocity.x,
            jumpPower
        );

        currentJumpCount++;

        return true;
    }

    // 접지 판정 범위를 씬 뷰에 빨간 상자로 보여준다
    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawCube(
            transform.position + Vector3.down * groundDist_ * 0.5f,
            new Vector3(0.3f, groundDist_)
        );
    }
}
