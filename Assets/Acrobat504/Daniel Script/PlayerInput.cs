
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    PlayerMovement movement;
    PlayerBattle battle;
    PlayerAnimater animater;

    public Vector2 axis;
    float verticalInput;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        battle = GetComponent<PlayerBattle>();
        animater = GetComponent<PlayerAnimater>();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.wKey.wasPressedThisFrame)
        {
            Debug.Log("W 키 입력 감지");
        }
    }

    public void OnMove(InputValue value)
    {
        Debug.Log("1");
        Vector2 axis_ = value.Get<Vector2>();

        axis = new Vector2(axis_.x, 0);
        verticalInput = axis_.y;

        battle.SetHovering(axis_.y > 0.5f);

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

    public void OnHovering(InputValue value)
    {
        battle.SetHovering(value.isPressed);
    }

    public void OnSkill1()
    {
        battle.Skill1();
    }
}
