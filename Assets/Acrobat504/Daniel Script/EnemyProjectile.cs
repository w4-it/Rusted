using UnityEngine;

// 원거리 적이 쏘는 탄환.
// 플레이어에게 맞으면 피해를 주고 사라지고, 벽에 맞아도 사라진다.
// 다른 적은 통과한다. 적들끼리 서로의 탄에 막히지 않게 하기 위해서다.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] float speed = 8f;      // 날아가는 속도
    [SerializeField] float lifeTime = 4f;   // 아무것도 맞히지 못했을 때 사라지기까지의 시간(초)

    Rigidbody2D rb;
    EntityHealth owner;  // 이 탄을 쏜 적. 피해를 줄 때 가해자로 넘긴다
    int damage = 1;
    bool used;           // 이미 터졌는지. 한 프레임에 두 번 처리되는 것을 막는다

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        // 물리 충돌에 밀려나지 않도록 Kinematic으로 두고 속도만 직접 준다
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        // 이 설정이 없으면 Kinematic 탄환이 벽을 그냥 통과해버린다
        rb.useFullKinematicContacts = true;

        Collider2D col = GetComponent<Collider2D>();

        // 콜라이더를 깜빡하고 안 넣었어도 동작하도록 직접 만들어 붙인다
        if (col == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.2f;
            col = circle;
        }

        col.isTrigger = true;
    }

    // 발사 직후 호출해서 방향과 피해량을 정한다
    public void Init(Vector2 dir, EntityHealth owner, int dmg)
    {
        this.owner = owner;
        damage = dmg;

        dir = dir.normalized;
        rb.linearVelocity = dir * speed;

        // 날아가는 방향으로 탄환 그림을 회전시킨다
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        // 시간이 지나도 아무것도 못 맞히면 알아서 사라지게 예약한다
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if(used) return;

        PlayerBattle player = other.GetComponentInParent<PlayerBattle>();

        if (player != null)
        {
            // 대시 중이거나 무적이면 통과시킨다. 탄도 사라지지 않는다
            if (player.inDash || player.IsInvincible) return;

            bool hurt = true;
            EnemyCollision hit = player.GetComponent<EnemyCollision>();

            // 무적 시간 처리가 있는 컴포넌트가 있으면 그쪽을 거친다.
            // 그쪽에서 false를 돌려주면 아직 무적이라는 뜻이므로 탄을 터뜨리지 않는다
            if (hit != null)
                hurt = hit.TakeHit(damage, owner, rb.linearVelocity);
            else if (player.health != null)
                player.health.GetDamage(damage, owner, rb.linearVelocity);

            if (hurt) Break();
            return;
        }

        // 트리거는 지형이 아니므로 무시한다(감지 범위 등)
        if (other.isTrigger) return;

        // 체력이 있는 대상 = 다른 적. 통과시킨다
        if (other.GetComponentInParent<EntityHealth>() != null) return;

        // 남은 것은 벽이나 바닥이므로 여기서 사라진다
        Break();
    }

    void Break()
    {
        used = true;
        Destroy(gameObject);
    }
}
