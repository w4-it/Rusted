
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    PlayerMovement movement;
    PlayerBattle battle;
    PlayerAnimater animater;
    Camera cam;

    public Vector2 axis;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        battle = GetComponent<PlayerBattle>();
        animater = GetComponent<PlayerAnimater>();
        cam = Camera.main;
    }

    public void OnMove(InputValue value)
    {
        Vector2 axis_ = value.Get<Vector2>();

        axis = new Vector2(axis_.x, 0);
    }

    public bool HasAxis()
    {
        return axis.x != 0 || axis.y != 0;
    }

    public void OnJump(InputValue value)
    {
        if (battle.IsDead || !value.isPressed)
            return;

        if (movement.Jump())
        {
            animater.Jump();
        }
    }

    public void OnAttack()
    {
        if (battle.IsDead)
            return;

        Vector2 dir = GetMouseDir();

        if (battle.Attack(dir))
        {
            animater.Face(dir.x);
            animater.Attack();
        }
    }

    public void OnDash()
    {
        if (battle.IsDead)
            return;

        battle.Dash(GetMouseDir());
    }

    Vector2 GetMouseDir()
    {
        float face = animater.direction == 0 ? 1 : (int)animater.direction;
        Vector2 fallback = Vector2.right * face;

        if(cam == null) cam = Camera.main;
        if (Mouse.current == null || cam == null)
            return fallback;

        Vector2 mouse = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 dir = mouse - (Vector2)transform.position;

        if (dir.sqrMagnitude < 0.04f)
            return fallback;

        return dir.normalized;
    }

    public void OnHovering(InputValue value)
    {
        if (battle.IsDead)
            return;

        battle.SetHovering(value.isPressed);
    }

    public void OnSkill1()
    {
        if (battle.IsDead)
            return;

        battle.Skill1();
    }
}
