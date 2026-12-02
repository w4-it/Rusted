
using UnityEngine;

public class PlayerAnimater : MonoBehaviour
{
    Animator animator;

    public float direction;

    EntityStat stat;
    PlayerMovement movement;

    bool isDead;

    // 이전 접지 상태
    bool wasGrounded = true;

    void Start()
    {
        animator = GetComponent<Animator>();
        stat = GetComponent<EntityStat>();
        movement = GetComponent<PlayerMovement>();

        if (movement != null)
        {
            wasGrounded = movement.OnGround();
        }
    }

    public void SetMoving(bool val, Vector2 axis)
    {
        if (animator == null || isDead)
            return;

        animator.SetBool("isMoving", val);

        float baseSpeed = stat.GetBaseValue("moveSpeed");
        float moveRate = baseSpeed > 0
            ? stat.GetResultValue("moveSpeed") / baseSpeed
            : 1;

        animator.SetFloat("moveSpeed", moveRate);

        if (val)
        {
            if (axis.x > 0)
                direction = 1;
            else if (axis.x < 0)
                direction = -1;

            transform.localScale = new Vector2(
                Mathf.Abs(transform.localScale.x) * -direction,
                transform.localScale.y
            );
        }
    }

    public void Face(float dirX)
    {
        if (isDead || Mathf.Abs(dirX) < 0.01f)
            return;

        direction = dirX > 0 ? 1 : -1;

        transform.localScale = new Vector2(
            Mathf.Abs(transform.localScale.x) * -direction,
            transform.localScale.y
        );
    }

    public void SetAirState(float velocityY, bool grounded)
    {
        if (animator == null || isDead)
            return;

        animator.SetFloat("velocityY", velocityY);
        animator.SetBool("isGrounded", grounded);

        if (wasGrounded && !grounded)
        {
            animator.SetTrigger("Jump");
        }

        wasGrounded = grounded;
    }

    public void SetGrounded(bool val)
    {
        if (animator == null || isDead)
            return;

        animator.SetBool("isGrounded", val);
    }

    public void Jump()
    {
        if (animator != null && !isDead)
            animator.SetTrigger("Jump");
    }

    public void Attack()
    {
        if (animator != null && !isDead)
            animator.SetTrigger("Attack");
    }

    public void Hit()
    {
        if (animator != null && !isDead)
            animator.SetTrigger("Hit");
    }

    // 사망 애니메이션
    public void Dead()
    {
        if (animator == null || isDead)
            return;

        isDead = true;

        animator.ResetTrigger("Hit");
        animator.ResetTrigger("Attack");
        animator.ResetTrigger("Jump");

        animator.SetBool("isMoving", false);

        animator.SetTrigger("Dead");
    }

    // 부활 시 애니메이션 초기화
    public void Revive()
    {
        if (animator == null)
            return;

        isDead = false;

        // 사망 애니메이션 상태 초기화
        animator.Rebind();
        animator.Update(0f);

        animator.ResetTrigger("Dead");
        animator.ResetTrigger("Hit");
        animator.ResetTrigger("Attack");
        animator.ResetTrigger("Jump");

        animator.SetBool("isMoving", false);

        bool grounded = movement != null && movement.OnGround();

        animator.SetBool("isGrounded", grounded);
        animator.SetFloat("velocityY", 0f);

        wasGrounded = grounded;
    }

    public void Play(string id)
    {
        if (animator != null && !isDead)
            animator.Play(id);
    }
}
