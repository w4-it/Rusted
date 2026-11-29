
using UnityEngine;
using UnityEngine.InputSystem;

// Input System이 보내주는 입력을 받아 각 기능으로 넘겨주는 창구.
// 함수 이름(OnMove, OnJump 등)은 Input Actions에 등록된 액션 이름과 일치해야 자동으로 호출된다.
public class PlayerInput : MonoBehaviour
{
    PlayerMovement movement;
    PlayerBattle battle;
    PlayerAnimater animater;
    Camera cam;

    // 현재 이동 입력. PlayerController가 매 프레임 읽어간다
    public Vector2 axis;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        battle = GetComponent<PlayerBattle>();
        animater = GetComponent<PlayerAnimater>();
        cam = Camera.main;
    }

    // 이동 입력. 세로 입력은 버리고 좌우만 사용한다.
    // 세로값을 공중부양에 연결하면, 점프 키를 누른 채 좌우로 움직일 때 의도치 않게 떠오른다
    public void OnMove(InputValue value)
    {
        Vector2 axis_ = value.Get<Vector2>();

        axis = new Vector2(axis_.x, 0);
    }

    // 이동 입력이 들어와 있는지 확인한다
    public bool HasAxis()
    {
        return axis.x != 0 || axis.y != 0;
    }

    // 점프. isPressed 검사가 있어야 꾹 눌렀을 때 연속으로 발동하지 않는다
    public void OnJump(InputValue value)
    {
        if (battle.IsDead || !value.isPressed)
            return;

        // 실제로 점프에 성공했을 때만 애니메이션을 재생한다(횟수 소진 시 재생 안 함)
        if (movement.Jump())
        {
            animater.Jump();
        }
    }

    // 공격. 마우스 방향으로 휘두른다
    public void OnAttack()
    {
        if (battle.IsDead)
            return;

        Vector2 dir = GetMouseDir();

        // 쿨타임에 걸리면 false가 오므로, 그때는 애니메이션도 재생하지 않는다
        if (battle.Attack(dir))
        {
            animater.Face(dir.x);
            animater.Attack();
        }
    }

    // 대시. 마우스 방향으로 순간이동한다
    public void OnDash()
    {
        if (battle.IsDead)
            return;

        battle.Dash(GetMouseDir());
    }

    // 플레이어에서 마우스 커서를 향하는 방향을 구한다
    Vector2 GetMouseDir()
    {
        // 마우스를 읽지 못할 때 대신 쓸 방향. 지금 바라보는 쪽으로 한다
        float face = animater.direction == 0 ? 1 : (int)animater.direction;
        Vector2 fallback = Vector2.right * face;

        if(cam == null) cam = Camera.main;
        if (Mouse.current == null || cam == null)
            return fallback;

        Vector2 mouse = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 dir = mouse - (Vector2)transform.position;

        // 커서가 캐릭터와 거의 겹쳐 있으면 방향이 불안정하므로 기본 방향을 쓴다
        if (dir.sqrMagnitude < 0.04f)
            return fallback;

        return dir.normalized;
    }

    // 공중부양. 누르는 동안 켜지고 떼면 꺼진다
    public void OnHovering(InputValue value)
    {
        if (battle.IsDead)
            return;

        battle.SetHovering(value.isPressed);
    }

    // 스킬 1
    public void OnSkill1()
    {
        if (battle.IsDead)
            return;

        battle.Skill1();
    }
}
