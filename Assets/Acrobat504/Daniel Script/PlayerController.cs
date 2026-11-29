using UnityEngine;

[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerAnimater))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public PlayerInput Input;
    public PlayerMovement movement;
    public PlayerAnimater animator;
    Rigidbody2D rigid;
    PlayerBattle battle;

    void Start()
    {
        Input = GetComponent<PlayerInput>();
        movement = GetComponent<PlayerMovement>();
        animator = GetComponent<PlayerAnimater>();
        rigid = GetComponent<Rigidbody2D>();
        battle = GetComponent<PlayerBattle>();
    }

    void Update()
    {
        bool locked = battle != null && battle.MovementLocked;

        if (!locked)
            movement.Move(Input.axis);

        animator.SetMoving(!locked && Input.HasAxis(), Input.axis);
        animator.SetAirState(rigid.linearVelocity.y, movement.OnGround());
    }
}