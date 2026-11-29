using UnityEngine;

// 속도를 보고 스프라이트를 직접 갈아끼우는 구버전 애니메이션 처리.
// 현재 플레이어는 PlayerAnimater + Animator 조합을 쓰므로 이 컴포넌트는 붙어 있지 않다.
// SetSprite가 Animator 자체를 꺼버리기 때문에, Animator를 쓰는 오브젝트에 같이 붙이면 서로 충돌한다.
public class EntityAnimation : MonoBehaviour
{
    Rigidbody2D rigid;
    Animator animator;
    SpriteRenderer sr;

    [SerializeField] Sprite moveSprite;       // 이동 중에 보여줄 그림
    [SerializeField] Sprite jumpStartSprite;  // 점프를 시작할 때 보여줄 그림
    [SerializeField] Sprite jumpEndSprite;    // 착지할 때 보여줄 그림

    // 직전 프레임의 상태. 상태가 바뀌는 순간만 잡아내기 위해 보관한다
    bool wasMoving = false;
    bool wasJumping = false;

    [SerializeField] float moveThreshold = 0.1f;        // 이 속도를 넘으면 이동 중으로 본다
    [SerializeField] float jumpThreshold = 1f;          // 세로 속도가 이 값을 넘으면 공중에 있다고 본다
    [SerializeField] float jumpEndSpriteDuration = 1f;  // 착지 그림을 유지하는 시간(초)

    void Start()
    {
        rigid = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        float xSpeed = rigid.linearVelocity.x;
        float ySpeed = rigid.linearVelocity.y;

        // 이동 방향에 맞춰 좌우를 뒤집는다
        if (Mathf.Abs(xSpeed) > 0.01f)
        {
            float dir = xSpeed > 0 ? 1 : -1;
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * dir, transform.localScale.y, transform.localScale.z);
        }

        bool isJumping = Mathf.Abs(ySpeed) > jumpThreshold;
        bool isMoving = Mathf.Abs(xSpeed) > moveThreshold;

        // 땅에 있다가 공중으로 뜬 순간
        if (isJumping && !wasJumping)
        {
            SetSprite(jumpStartSprite);
        }
        // 공중에 있다가 착지한 순간. 잠시 착지 그림을 보여준 뒤 기본으로 돌아간다
        else if (!isJumping && wasJumping)
        {
            SetSprite(jumpEndSprite);
            Invoke(nameof(ReturnToIdle), jumpEndSpriteDuration);
        }
        // 땅에 있을 때만 걷기/멈춤 전환을 처리한다
        else if (!isJumping)
        {
            // 멈춰 있다가 움직이기 시작한 순간
            if (isMoving && !wasMoving)
            {
                // 착지 복귀 예약이 걸려 있으면 취소한다. 걷는 중에 Idle로 돌아가면 안 되기 때문
                CancelInvoke(nameof(ReturnToIdle));
                SetSprite(moveSprite);
            }
            // 움직이다가 멈춘 순간
            else if (!isMoving && wasMoving)
            {
                ReturnToIdle();
            }
        }

        // 이번 프레임의 상태를 다음 비교용으로 저장한다
        wasJumping = isJumping;
        wasMoving = isMoving;
    }

    // 스프라이트를 직접 지정한다.
    // Animator가 켜져 있으면 매 프레임 그림을 덮어쓰므로, 꺼야 수동 지정이 유지된다
    void SetSprite(Sprite sprite)
    {
        animator.enabled = false;
        sr.sprite = sprite;
    }

    // Animator를 다시 켜고 기본 상태로 돌려보낸다
    void ReturnToIdle()
    {
        animator.enabled = true;
        animator.Play("Idle");
    }
}
