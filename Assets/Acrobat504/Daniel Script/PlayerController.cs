
using UnityEngine;

// 플레이어 컴포넌트들을 매 프레임 묶어서 돌리는 조립 담당.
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
        // 사망하면 애니메이션 갱신을 중단한다.
        if (battle != null && battle.IsDead)
            return;

        bool locked = battle != null && battle.MovementLocked;

        // 이동
        if (!locked)
            movement.Move(Input.axis);

        // 이동 애니메이션
        animator.SetMoving(
            !locked && Input.HasAxis(),
            Input.axis
        );

        // 대시 중에는 공중 애니메이션 갱신을 중단한다.
        if (battle != null && battle.inDash)
            return;

        // 공중 및 착지 애니메이션
        animator.SetAirState(
            rigid.linearVelocity.y,
            movement.OnGround()
        );
    }
}
