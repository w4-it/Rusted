using UnityEngine;

public class RangedEnemyController : EnemyController
{
    [Header("Ranged")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Vector2 aimOffset;
    [SerializeField] private int projectileDamage = 1;

    [Header("Keep Distance")]
    [SerializeField] private float retreatDistance = 3f;
    [SerializeField] private float retreatSpeed = 2f;

    protected override void Attack()
    {
        FaceTarget();

        if(Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;

        Shoot();
    }

    protected override void OnAttackMove()
    {
        Transform target = detection.Target;

        if (target == null)
        {
            StopHorizontal();
            return;
        }

        float diff = target.position.x - rb.position.x;

        if (Mathf.Abs(diff) < retreatDistance)
            rb.linearVelocity = new Vector2(-Mathf.Sign(diff) * retreatSpeed, rb.linearVelocity.y);
        else
            StopHorizontal();
    }

    void FaceTarget()
    {
        Transform t = detection.Target;
        if(t == null) return;

        SetFacingDirection(t.position.x > transform.position.x);
    }

    void Shoot()
    {
        Transform t = detection.Target;
        if (t == null || projectilePrefab == null) return;

        Vector2 from = firePoint != null ? firePoint.position : transform.position;
        Vector2 to = (Vector2)t.position + aimOffset;

        EnemyProjectile p = Instantiate(projectilePrefab, from, Quaternion.identity);
        p.Init(to - from, health, projectileDamage);
    }
}
