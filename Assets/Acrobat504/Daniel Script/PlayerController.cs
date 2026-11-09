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

    void Start()
    {
        Input = GetComponent<PlayerInput>();
        movement = GetComponent<PlayerMovement>();
        animator = GetComponent<PlayerAnimater>();
        rigid = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        movement.Move(Input.axis);
        animator.SetMoving(Input.HasAxis(), Input.axis);
        animator.SetAirState(rigid.linearVelocity.y, movement.OnGround());
    }
}