using UnityEngine;

// 플레이어 컴포넌트들을 매 프레임 묶어서 돌리는 조립 담당.
// 직접 계산하는 것은 없고, 입력을 읽어 이동과 애니메이션에 넘겨주는 역할만 한다.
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
        // 사망, 대시, 공격 중에는 조작이 막힌다. 판단은 PlayerBattle이 내린다
        bool locked = battle != null && battle.MovementLocked;

        if (!locked)
            movement.Move(Input.axis);

        // 조작이 막힌 동안에는 걷기 애니메이션도 멈춘다.
        // 그러지 않으면 공격 중에 제자리걸음을 하는 것처럼 보인다
        animator.SetMoving(!locked && Input.HasAxis(), Input.axis);

        // 공중 상태는 조작 잠금과 무관하게 항상 갱신한다
        animator.SetAirState(rigid.linearVelocity.y, movement.OnGround());
    }
}
