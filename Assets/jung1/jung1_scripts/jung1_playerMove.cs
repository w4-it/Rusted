using UnityEngine;
using UnityEngine.InputSystem;

public class jung1_playerMove : MonoBehaviour
{
    [Header("이동 및 점프 설정")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 12f;

    [Header("바닥 감지 설정")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private float moveInputX;
    private bool isGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Input System Action: "Move" (Vector2)
    private void OnMove(InputValue value)
    {
        moveInputX = value.Get<Vector2>().x;
    }

    // Input System Action: "Jump" (Button)
    private void OnJump(InputValue value)
    {
        // 바닥에 닿아있을 때만 점프 수행
        if (value.isPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }
    }

    private void Update()
    {
        // Ground Check 오브젝트 위치 기준 바닥 감지
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundLayer);
        }
    }

    private void FixedUpdate()
    {
        // 물리 좌우 이동 처리
        rb.linearVelocity = new Vector2(moveInputX * moveSpeed, rb.linearVelocity.y);
    }

    private void OnDrawGizmosSelected()
    {
        // 에디터에서 바닥 감지 범위 시각화
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
        }
    }
}

