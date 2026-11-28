using UnityEngine;

public class PlayerAnimater : MonoBehaviour
{
    Animator animator;

    public float direction;

    EntityStat stat;

    PlayerMovement movement;
    void Start()
    {
        animator = GetComponent<Animator>();
        stat = GetComponent<EntityStat>();
        movement = GetComponent<PlayerMovement>();
    }

    public void SetMoving(bool val, Vector2 axis)
    {
        if (animator != null)
        {
            animator.SetBool("isMoving", val);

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

            transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x) * -direction, transform.localScale.y);
        }
    }

    public void Face(float dirX)
    {
        if (Mathf.Abs(dirX) < 0.01f)
            return;

        direction = dirX > 0 ? 1 : -1;

        transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x) * -direction, transform.localScale.y);
    }

    public void SetAirState(float velocityY, bool grounded)
    {
        animator.SetFloat("velocityY", velocityY);
        animator.SetBool("isGrounded", grounded);
    }

    public void SetGrounded(bool val)
    {
        animator.SetBool("isGrounded", val);
    }

    public void Jump()
    {
        if (animator != null)
            animator.SetTrigger("Jump");
    }

    public void Attack()
    {
        if (animator != null)
            animator.SetTrigger("Attack");
    }

    public void Hit()
    {
        if (animator != null)
            animator.SetTrigger("Hit");
    }

    public void Dead()
    {
        if (animator != null)
            animator.SetTrigger("Dead");
    }

    public void Play(string id)
    {
        animator.Play(id);
    }
}
