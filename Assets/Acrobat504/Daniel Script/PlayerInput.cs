using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    PlayerMovement movement;

    PlayerBattle battle;

    Animator animator;

    PlayerAnimater animater;



    public Vector2 axis;
    float verticalInput;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        battle = GetComponent<PlayerBattle>();
        animater = GetComponent<PlayerAnimater>();
    }

    public void OnMove(InputValue value)
    {
        Vector2 axis_ = value.Get<Vector2>();

        axis = new Vector2(axis_.x, 0);

        verticalInput = axis_.y;

        animater.Play("walk");
    }

    public bool HasAxis()
    {
        return axis.x != 0 || axis.y != 0;
    }

    public void OnJump(InputValue value)
    {
        if (movement.Jump())
        {
            animater.Play("jump");
        }
    }

    public void OnAttack()
    {
        battle.Attack();
        //animator.Play("Attack 1");
    }

    public void OnDash()
    {
        if (verticalInput < -0.5f)
        {
            battle.Dash(Vector2.down);
        }
        else
        {
            battle.Dash(Vector2.right * (int)animater.direction);
        }
    }

    public void OnSkill1()
    {
        battle.Skill1();
    }
}
