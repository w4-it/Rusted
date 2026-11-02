using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;



public class jung1_playerMove : MonoBehaviour
{

    
    public float moveSpeed = 5f;
    public float jumpPower = 10f;

    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private float moveX;
    private bool isGrounded;
    private bool jumpPressed;

    public static bool isMove = true;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // 좌우 이동 입력

        
        moveX = 0f;
        if (isMove)
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed ||
                Keyboard.current.leftArrowKey.isPressed)
                {
                    moveX = -1f;
                }

                if (Keyboard.current.dKey.isPressed ||
                Keyboard.current.rightArrowKey.isPressed)
                {
                    moveX = 1f;
                }

                // 점프 키를 누른 순간 감지
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    jumpPressed = true;
                }
            }

        // 바닥에 닿아 있는지 확인
        isGrounded = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        );
            
        }
    }

    void FixedUpdate()
    {
        // 좌우 이동: 기존의 수직 속도는 유지
        rb.linearVelocity = new Vector2(
            moveX * moveSpeed,
            rb.linearVelocity.y
        );

        // 바닥에 있을 때만 점프
        if (jumpPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpPower
            );
        }

        // 점프 입력을 한 번 처리한 뒤 초기화
        jumpPressed = false;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(
            groundCheck.position,
            groundCheckSize
        );
    }
}
