using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] float speed = 8f;
    [SerializeField] float lifeTime = 4f;

    Rigidbody2D rb;
    EntityHealth owner;
    int damage = 1;
    bool used;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        Collider2D col = GetComponent<Collider2D>();

        if (col == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.2f;
            col = circle;
        }

        col.isTrigger = true;
    }

    public void Init(Vector2 dir, EntityHealth owner, int dmg)
    {
        this.owner = owner;
        damage = dmg;

        dir = dir.normalized;
        rb.linearVelocity = dir * speed;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if(used) return;

        PlayerBattle player = other.GetComponentInParent<PlayerBattle>();

        if (player != null)
        {
            if (player.inDash || player.IsInvincible) return;

            bool hurt = true;
            EnemyCollision hit = player.GetComponent<EnemyCollision>();

            if (hit != null)
                hurt = hit.TakeHit(damage, owner, rb.linearVelocity);
            else if (player.health != null)
                player.health.GetDamage(damage, owner, rb.linearVelocity);

            if (hurt) Break();
            return;
        }

        if (other.isTrigger) return;

        if (other.GetComponentInParent<EntityHealth>() != null) return;

        Break();
    }

    void Break()
    {
        used = true;
        Destroy(gameObject);
    }
}
