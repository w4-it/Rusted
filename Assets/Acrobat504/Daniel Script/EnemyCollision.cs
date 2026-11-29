
using System.Collections;
using UnityEngine;

public class EnemyCollision : MonoBehaviour
{
    public int damage = 1;
    public float damageInterval = 1f;
    public float invulnerabilityDuration = 0.75f;
    public float blinkInterval = 0.1f;
    public Color blinkColor = Color.red;

    EntityHealth entityHealth;
    SpriteRenderer spriteRenderer;

    bool isInvulnerable;
    float nextDamageTime;
    Coroutine invulnerabilityCoroutine;

    void Awake()
    {
        entityHealth = GetComponent<EntityHealth>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryContactDamage(collision);
    }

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

        while (enemyTransform != null && !enemyTransform.CompareTag("Enemy"))
        {
            enemyTransform = enemyTransform.parent;
        }

        if (enemyTransform == null)
            return;

        EntityHealth enemyHealth = enemyTransform.GetComponentInParent<EntityHealth>();

        TakeHit(damage, enemyHealth);
    }

    public bool TakeHit(int hitDamage, EntityHealth attacker)
    {
        return TakeHit(hitDamage, attacker, Vector2.zero);
    }

    public bool TakeHit(int hitDamage, EntityHealth attacker, Vector2 hitDirection)
    {
        if (isInvulnerable || entityHealth == null)
            return false;

        entityHealth.GetDamage(hitDamage, attacker, hitDirection);

        nextDamageTime = Time.time + damageInterval;

        if (invulnerabilityCoroutine != null)
        {
            StopCoroutine(invulnerabilityCoroutine);
        }

        invulnerabilityCoroutine = StartCoroutine(InvulnerabilityEffect());

        return true;
    }

    IEnumerator InvulnerabilityEffect()
    {
        isInvulnerable = true;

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

        while (elapsedTime < invulnerabilityDuration)
        {
            spriteRenderer.color = blink ? originalColor : blinkColor;

            blink = !blink;

            yield return new WaitForSeconds(blinkInterval);

            elapsedTime += blinkInterval;
        }

        spriteRenderer.color = originalColor;

        isInvulnerable = false;
        invulnerabilityCoroutine = null;
    }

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
