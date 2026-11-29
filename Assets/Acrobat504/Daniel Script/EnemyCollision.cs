
using System.Collections;
using UnityEngine;

// 플레이어가 피해를 입었을 때의 무적 시간과 깜빡임 연출을 담당한다.
// 이름은 적 충돌이지만 실제로는 플레이어에 붙어 있고, 적의 탄환도 이 컴포넌트를 거쳐 피해를 준다.
// 접촉 피해(OnCollision)는 플레이어와 적의 물리 충돌을 꺼둔 뒤로는 발생하지 않는다.
public class EnemyCollision : MonoBehaviour
{
    public int damage = 1;                         // 적과 몸이 닿았을 때 받을 피해
    public float damageInterval = 1f;              // 계속 닿아 있을 때 피해가 다시 들어오는 간격(초)
    public float invulnerabilityDuration = 0.75f;  // 피격 후 무적 시간(초)
    public float blinkInterval = 0.1f;             // 깜빡이는 주기(초)
    public Color blinkColor = Color.red;           // 깜빡일 때 입혀지는 색

    EntityHealth entityHealth;
    SpriteRenderer spriteRenderer;

    bool isInvulnerable;
    float nextDamageTime;              // 이 시각이 지나야 접촉 피해를 다시 받는다
    Coroutine invulnerabilityCoroutine;

    void Awake()
    {
        entityHealth = GetComponent<EntityHealth>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    // 적과 처음 부딪힌 순간
    void OnCollisionEnter2D(Collision2D collision)
    {
        TryContactDamage(collision);
    }

    // 계속 맞닿아 있는 동안. 간격을 두고 반복해서 피해를 준다
    void OnCollisionStay2D(Collision2D collision)
    {
        if (Time.time >= nextDamageTime)
        {
            TryContactDamage(collision);
        }
    }

    void TryContactDamage(Collision2D collision)
    {
        Transform enemyTransform = collision.transform;

        // 부딪힌 콜라이더가 자식 오브젝트일 수 있으므로, 위로 거슬러 올라가며 Enemy 태그를 찾는다
        while (enemyTransform != null && !enemyTransform.CompareTag("Enemy"))
        {
            enemyTransform = enemyTransform.parent;
        }

        // 적이 아니면(벽 등) 아무 일도 없다
        if (enemyTransform == null)
            return;

        EntityHealth enemyHealth = enemyTransform.GetComponentInParent<EntityHealth>();

        TakeHit(damage, enemyHealth);
    }

    // 방향 없이 피해를 받는다
    public bool TakeHit(int hitDamage, EntityHealth attacker)
    {
        return TakeHit(hitDamage, attacker, Vector2.zero);
    }

    // 피해를 받는다. 실제로 피해가 들어갔으면 true, 무적이라 무시했으면 false를 돌려준다.
    // 탄환 쪽에서 이 반환값을 보고 터질지 말지 결정한다
    public bool TakeHit(int hitDamage, EntityHealth attacker, Vector2 hitDirection)
    {
        if (isInvulnerable || entityHealth == null)
            return false;

        entityHealth.GetDamage(hitDamage, attacker, hitDirection);

        nextDamageTime = Time.time + damageInterval;

        // 이전 깜빡임이 남아 있으면 멈추고 새로 시작한다
        if (invulnerabilityCoroutine != null)
        {
            StopCoroutine(invulnerabilityCoroutine);
        }

        invulnerabilityCoroutine = StartCoroutine(InvulnerabilityEffect());

        return true;
    }

    // 무적 시간 동안 스프라이트를 깜빡이게 한다
    IEnumerator InvulnerabilityEffect()
    {
        isInvulnerable = true;

        // 그릴 스프라이트가 없으면 연출 없이 시간만 흘려보낸다
        if (spriteRenderer == null)
        {
            yield return new WaitForSeconds(invulnerabilityDuration);
            isInvulnerable = false;
            invulnerabilityCoroutine = null;
            yield break;
        }

        Color originalColor = spriteRenderer.color;
        float elapsedTime = 0f;
        bool blink = false;

        // 원래 색과 깜빡임 색을 번갈아 입힌다
        while (elapsedTime < invulnerabilityDuration)
        {
            spriteRenderer.color = blink ? originalColor : blinkColor;

            blink = !blink;

            yield return new WaitForSeconds(blinkInterval);

            elapsedTime += blinkInterval;
        }

        // 끝나면 반드시 원래 색으로 되돌린다
        spriteRenderer.color = originalColor;

        isInvulnerable = false;
        invulnerabilityCoroutine = null;
    }

    // 깜빡이는 도중에 오브젝트가 꺼지면 빨간색으로 굳어버리므로, 여기서 상태를 정리한다
    void OnDisable()
    {
        if (invulnerabilityCoroutine != null)
        {
            StopCoroutine(invulnerabilityCoroutine);
        }

        isInvulnerable = false;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
    }
}
