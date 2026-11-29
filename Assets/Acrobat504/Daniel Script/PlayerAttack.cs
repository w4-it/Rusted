
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    EntityHealth entityHealth;
    EntityStat entityStat;
    Camera mainCamera;

    public float attackRange = 3f;
    public float attackCooldown = 0.3f;

    float lastAttackTime;

    void Awake()
    {
        entityHealth = GetComponent<EntityHealth>();
        entityStat = GetComponent<EntityStat>();
        mainCamera = Camera.main;
    }

    void Update()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
            Attack();
    }

    void Attack()
    {
        if (Time.time < lastAttackTime + attackCooldown)
            return;

        Vector2 mousePosition = mainCamera.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        Collider2D target = Physics2D.OverlapPoint(mousePosition);

        if (target == null)
            return;

        EntityHealth enemy = target.GetComponentInParent<EntityHealth>();

        if (enemy == null || enemy == entityHealth || enemy.isDeath)
            return;

        if (Vector2.Distance(transform.position, enemy.transform.position) > attackRange)
            return;

        float damage = entityStat.GetResultValue("attackDamage");

        enemy.GetDamage(damage, entityHealth);

        lastAttackTime = Time.time;
    }
}
