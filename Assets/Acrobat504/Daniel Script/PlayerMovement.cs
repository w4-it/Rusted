
using UnityEngine;

// 플레이어의 이동, 점프, 접지 판정과 이동 사운드를 담당한다.
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rigid;
    private EntityStat stat;

    [Header("Movement")]
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private float deceleration = 70f;

    [Header("Jump")]
    public float jumpPower = 12f;

    [SerializeField] private int maxJumpCount = 2;
    private int currentJumpCount = 0;

    [Header("Ground")]
    [SerializeField] private LayerMask groundMask_;
    [SerializeField] private float groundDist_ = 0.5f;

    [Header("Walk Sound")]
    [SerializeField] private AudioSource walkAudioSource;
    [SerializeField] private AudioClip walkSound;
    [SerializeField] private float walkSoundInterval = 0.35f;

    [Header("Jump Sound")]
    [SerializeField] private AudioSource jumpAudioSource;
    [SerializeField] private AudioClip jumpSound;

    [Header("Double Jump Sound")]
    [SerializeField] private AudioSource doubleJumpAudioSource;
    [SerializeField] private AudioClip doubleJumpSound;

    [Header("Landing Sound")]
    [SerializeField] private AudioSource landAudioSource;
    [SerializeField] private AudioClip landSound;

    private float nextWalkSoundTime;
    private bool wasGrounded;

    void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        stat = GetComponent<EntityStat>();

        wasGrounded = OnGround();
    }

    void FixedUpdate()
    {
        bool grounded = OnGround();

        if (grounded && rigid.linearVelocity.y <= 0.01f)
        {
            currentJumpCount = 0;
        }

        // 착지 사운드
        if (grounded && !wasGrounded)
        {
            PlaySound(landAudioSource, landSound);
        }

        wasGrounded = grounded;
    }

    // 가속도를 이용한 좌우 이동
    public void Move(Vector2 axis)
    {
        float moveSpeed = stat.GetResultValue("moveSpeed");

        float targetSpeed = axis.x * moveSpeed;

        float currentSpeed = rigid.linearVelocity.x;

        // 입력이 있으면 가속, 입력이 없으면 감속
        float changeRate = Mathf.Abs(axis.x) > 0.01f
            ? acceleration
            : deceleration;

        float newSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            changeRate * Time.deltaTime
        );

        rigid.linearVelocity = new Vector2(
            newSpeed,
            rigid.linearVelocity.y
        );

        // 지면 이동 사운드
        if (Mathf.Abs(axis.x) > 0.01f &&
            OnGround() &&
            rigid.linearVelocity.y <= 0.01f)
        {
            if (Time.time >= nextWalkSoundTime)
            {
                PlaySound(walkAudioSource, walkSound);

                nextWalkSoundTime =
                    Time.time + walkSoundInterval;
            }
        }
        else
        {
            nextWalkSoundTime = Time.time;
        }
    }

    // 외부에서 속도 지정
    public void SetVelocity(Vector2 dir)
    {
        rigid.linearVelocity = dir;
    }

    // 접지 판정
    public bool OnGround()
    {
        Vector2 center =
            transform.position + Vector3.down * groundDist_ * 0.5f;

        Vector2 size = new Vector2(0.3f, groundDist_);

        Collider2D[] cast = Physics2D.OverlapBoxAll(
            center,
            size,
            0f,
            groundMask_
        );

        return cast.Length > 0;
    }

    // 점프
    public bool Jump()
    {
        if (OnGround() && rigid.linearVelocity.y <= 0.01f)
        {
            currentJumpCount = 0;
        }

        if (currentJumpCount >= maxJumpCount)
            return false;

        // 두 번째 점프부터 게이지 소모
        if (currentJumpCount > 0)
        {
            PlayerBattle battle = GetComponent<PlayerBattle>();

            if (battle != null && !battle.UseJumpGauge())
                return false;
        }

        // 점프 사운드
        if (currentJumpCount == 0)
        {
            PlaySound(jumpAudioSource, jumpSound);
        }
        else
        {
            PlaySound(doubleJumpAudioSource, doubleJumpSound);
        }

        rigid.linearVelocity = new Vector2(
            rigid.linearVelocity.x,
            jumpPower
        );

        currentJumpCount++;

        return true;
    }

    // 개별 AudioSource를 이용한 사운드 재생
    private void PlaySound(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null)
            return;

        source.PlayOneShot(clip);
    }

    // 접지 판정 범위 표시
    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawCube(
            transform.position + Vector3.down * groundDist_ * 0.5f,
            new Vector3(0.3f, groundDist_)
        );
    }
}
