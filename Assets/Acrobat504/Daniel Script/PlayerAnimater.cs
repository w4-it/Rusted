using UnityEngine;

// 게임 로직과 Animator 사이를 이어주는 다리 역할.
// 다른 스크립트가 Animator 파라미터 이름을 직접 알 필요 없이, 여기 있는 함수만 호출하면 되게 한다.
// 좌우 반전도 여기서 처리한다.
public class PlayerAnimater : MonoBehaviour
{
    Animator animator;

    // 현재 바라보는 방향. 1 = 오른쪽, -1 = 왼쪽
    public float direction;

    EntityStat stat;

    PlayerMovement movement;
    void Start()
    {
        animator = GetComponent<Animator>();
        stat = GetComponent<EntityStat>();
        movement = GetComponent<PlayerMovement>();
    }

    // 이동 상태를 갱신한다. val = 움직이는 중인지, axis = 입력 방향
    public void SetMoving(bool val, Vector2 axis)
    {
        if (animator != null)
        {
            animator.SetBool("isMoving", val);

            // 이동 속도가 버프로 빨라지면 걷기 애니메이션도 같은 비율로 빨라지게 한다
            float baseSpeed = stat.GetBaseValue("moveSpeed");
            float moveRate = baseSpeed > 0 ? stat.GetResultValue("moveSpeed") / baseSpeed : 1;
            animator.SetFloat("moveSpeed", moveRate);
        }

        if (val)
        {
            if (axis.x > 0)
            {
                direction = 1;
            }
            else if (axis.x < 0)
            {
                direction = -1;
            }

            // 원본 그림이 왼쪽을 보고 있어서, 오른쪽을 볼 때 스케일이 음수가 된다.
            // 공격 이펙트 등 방향을 맞춰야 하는 곳은 이 규칙을 똑같이 따라야 한다
            transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x) * -direction, transform.localScale.y);
        }
    }

    // 이동과 무관하게 특정 방향을 바라보게 만든다(공격 방향 등)
    public void Face(float dirX)
    {
        // 입력이 거의 0이면 방향을 바꾸지 않는다
        if (Mathf.Abs(dirX) < 0.01f)
            return;

        direction = dirX > 0 ? 1 : -1;

        transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x) * -direction, transform.localScale.y);
    }

    // 공중 상태를 갱신한다. 점프/낙하/착지 애니메이션 분기에 쓰인다
    public void SetAirState(float velocityY, bool grounded)
    {
        animator.SetFloat("velocityY", velocityY);
        animator.SetBool("isGrounded", grounded);
    }

    // 접지 여부만 따로 갱신한다
    public void SetGrounded(bool val)
    {
        animator.SetBool("isGrounded", val);
    }

    // 점프 애니메이션 재생
    public void Jump()
    {
        if (animator != null)
            animator.SetTrigger("Jump");
    }

    // 공격 애니메이션 재생
    public void Attack()
    {
        if (animator != null)
            animator.SetTrigger("Attack");
    }

    // 피격 애니메이션 재생
    public void Hit()
    {
        if (animator != null)
            animator.SetTrigger("Hit");
    }

    // 사망 애니메이션 재생
    public void Dead()
    {
        if (animator != null)
            animator.SetTrigger("Dead");
    }

    // 상태 이름을 직접 지정해서 즉시 재생한다. 전환 조건을 무시하고 바로 넘어간다
    public void Play(string id)
    {
        animator.Play(id);
    }
}
