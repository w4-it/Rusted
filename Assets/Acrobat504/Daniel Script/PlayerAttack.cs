
using UnityEngine;
using UnityEngine.InputSystem;

// 마우스로 적을 직접 찍어서 때리는 구버전 공격 방식.
// 지금 플레이어는 PlayerBattle 의 Attack 을 쓰므로 이 컴포넌트는 붙어 있지 않다.
// 같이 붙이면 한 번 클릭에 두 번 공격하게 된다.
public class PlayerAttack : MonoBehaviour
{
    EntityHealth entityHealth;
    EntityStat entityStat;
    Camera mainCamera;

    public float attackRange = 3f;      // 이 거리 밖의 적은 찍어도 안 맞는다
    public float attackCooldown = 0.3f; // 다음 공격까지 기다려야 하는 시간(초)

    float lastAttackTime;

    void Awake()
    {
        entityHealth = GetComponent<EntityHealth>();
        entityStat = GetComponent<EntityStat>();
        mainCamera = Camera.main;
    }

    void Update()
    {
        // 마우스가 없는 환경에서는 아무것도 하지 않는다
        if (Mouse.current == null)
            return;

        // 누른 순간에만 반응한다. 꾹 눌러도 연타되지 않는다
        if (Mouse.current.leftButton.wasPressedThisFrame)
            Attack();
    }

    void Attack()
    {
        if (Time.time < lastAttackTime + attackCooldown)
            return;

        // 화면 좌표인 마우스 위치를 게임 월드 좌표로 바꾼다
        Vector2 mousePosition = mainCamera.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        // 그 지점에 걸치는 콜라이더를 찾는다
        Collider2D target = Physics2D.OverlapPoint(mousePosition);

        if (target == null)
            return;

        EntityHealth enemy = target.GetComponentInParent<EntityHealth>();

        // 체력이 없는 것, 자기 자신, 이미 죽은 것은 때리지 않는다
        if (enemy == null || enemy == entityHealth || enemy.isDeath)
            return;

        // 마우스로 찍었어도 너무 멀면 공격이 닿지 않는다
        if (Vector2.Distance(transform.position, enemy.transform.position) > attackRange)
            return;

        float damage = entityStat.GetResultValue("attackDamage");

        enemy.GetDamage(damage, entityHealth);

        // 실제로 때렸을 때만 쿨타임을 시작한다
        lastAttackTime = Time.time;
    }
}
