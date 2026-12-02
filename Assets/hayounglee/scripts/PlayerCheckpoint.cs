
using UnityEngine;
using System.Collections;
using UnityEngine.UI;

[RequireComponent(typeof(EntityHealth))]
public class PlayerCheckpoint : MonoBehaviour
{
    [Header("Checkpoint")]
    private Vector3 checkpointPosition;
    private CheckpointPoint lastCheckpoint;

    [Header("Screen Fade")]
    [SerializeField] private Image blackImage;
    [SerializeField] private float fadeSpeed = 2f;
    [SerializeField] private float waitTime = 1.5f;

    [Header("Damage Screen Effect")]
    [SerializeField] private Image damageImage;
    [SerializeField] private float damageAlpha = 0.35f;
    [SerializeField] private float damageFadeSpeed = 2f;
    [SerializeField] private float damageDisplayTime = 0.15f;

    [Header("Camera")]
    [SerializeField] private Jung1_BackGroundFallow backGroundFallow;

    [Header("Health UI")]
    [SerializeField] private HeartUI heartUI;

    private EntityHealth health;
    private PlayerBattle battle;
    private PlayerAnimater playerAnimater;
    private Rigidbody2D rigid;

    private bool isRespawning = false;
    private bool instantDeath = false;

    private Coroutine damageCoroutine;

    private void Awake()
    {
        health = GetComponent<EntityHealth>();
        battle = GetComponent<PlayerBattle>();
        playerAnimater = GetComponent<PlayerAnimater>();
        rigid = GetComponent<Rigidbody2D>();

        checkpointPosition = transform.position;

        if (blackImage != null)
            blackImage.color = new Color(0, 0, 0, 0);

        if (damageImage != null)
            damageImage.color = new Color(1, 0, 0, 0);
    }

    private void Start()
    {
        if (health != null)
        {
            health.OnDeath(OnPlayerDeath);
            health.OnDamage(OnPlayerDamage);
        }
    }

    // 체크포인트 감지
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isRespawning)
            return;

        CheckpointPoint checkpoint =
            other.GetComponent<CheckpointPoint>();

        if (checkpoint == null)
            checkpoint = other.GetComponentInParent<CheckpointPoint>();

        if (checkpoint == null)
            return;

        // 이미 저장한 체크포인트라면 무시
        if (checkpoint == lastCheckpoint)
            return;

        SaveCheckpoint(checkpoint);
    }

    // 체크포인트 저장
    private void SaveCheckpoint(CheckpointPoint checkpoint)
    {
        checkpointPosition = transform.position;
        lastCheckpoint = checkpoint;

        Debug.Log("체크포인트 저장: " + checkpoint.name);
    }

    // 즉사 여부 설정
    public void SetInstantDeath()
    {
        instantDeath = true;
    }

    // 피격 시 빨간 화면
    private void OnPlayerDamage(EntityHealth.Context ctx)
    {
        if (isRespawning || damageImage == null)
            return;

        if (damageCoroutine != null)
            StopCoroutine(damageCoroutine);

        damageCoroutine = StartCoroutine(DamageScreenEffect());
    }

    private IEnumerator DamageScreenEffect()
    {
        float alpha = 0f;

        while (alpha < damageAlpha)
        {
            alpha = Mathf.MoveTowards(
                alpha,
                damageAlpha,
                damageFadeSpeed * Time.deltaTime
            );

            damageImage.color = new Color(1f, 0f, 0f, alpha);

            yield return null;
        }

        yield return new WaitForSeconds(damageDisplayTime);

        while (alpha > 0f)
        {
            alpha = Mathf.MoveTowards(
                alpha,
                0f,
                damageFadeSpeed * Time.deltaTime
            );

            damageImage.color = new Color(1f, 0f, 0f, alpha);

            yield return null;
        }

        damageCoroutine = null;
    }

    private void OnPlayerDeath(EntityHealth.Context ctx)
    {
        if (isRespawning)
            return;

        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        isRespawning = true;

        // 피격 효과 제거
        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
            damageCoroutine = null;
        }

        if (damageImage != null)
            damageImage.color = new Color(1f, 0f, 0f, 0f);

        jung1_playerMove.isMove = false;

        float alpha = 0f;

        // 즉사라면 즉시 암전
        if (instantDeath)
        {
            alpha = 1f;
            SetBlackAlpha(1f);
        }
        else
        {
            while (alpha < 1f)
            {
                alpha = Mathf.MoveTowards(
                    alpha,
                    1f,
                    fadeSpeed * Time.deltaTime
                );

                SetBlackAlpha(alpha);

                yield return null;
            }
        }

        // 플레이어 위치 초기화
        if (rigid != null)
        {
            rigid.linearVelocity = Vector2.zero;
            rigid.position = checkpointPosition;
        }
        else
        {
            transform.position = checkpointPosition;
        }

        // 체력 부활
        if (health != null)
            health.Revive();

        // 전투 시스템 부활
        if (battle != null)
            battle.Revive();

        // 애니메이션 부활
        if (playerAnimater != null)
            playerAnimater.Revive();

        // 체력 UI 갱신
        if (heartUI != null)
            heartUI.ForceRefresh();

        // 카메라 위치 조정
        if (backGroundFallow != null)
        {
            backGroundFallow.Invoke(
                nameof(backGroundFallow.SetBasicLocation),
                1f
            );
        }

        yield return new WaitForSeconds(waitTime);

        // 화면 밝아짐
        while (alpha > 0f)
        {
            alpha = Mathf.MoveTowards(
                alpha,
                0f,
                fadeSpeed * Time.deltaTime
            );

            SetBlackAlpha(alpha);

            yield return null;
        }

        jung1_playerMove.isMove = true;

        instantDeath = false;
        isRespawning = false;

        Debug.Log("체크포인트 부활 완료!");
    }

    private void SetBlackAlpha(float alpha)
    {
        if (blackImage != null)
        {
            blackImage.color = new Color(
                0f, 0f, 0f, alpha
            );
        }
    }
}
