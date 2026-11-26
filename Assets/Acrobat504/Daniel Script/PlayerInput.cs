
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
        Debug.Log("1");
        Vector2 axis_ = value.Get<Vector2>();

        axis = new Vector2(axis_.x, 0);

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

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            OnAttack();
    }

    public void OnAttack()
    {
        Vector2 dir = GetMouseDir();

        if (battle.Attack(dir))
            animater.Face(dir.x);
    }

    public void OnDash()
    {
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
        battle.SetHovering(value.isPressed);
    }

    public void OnSkill1()
    {
        battle.Skill1();
    }
}
