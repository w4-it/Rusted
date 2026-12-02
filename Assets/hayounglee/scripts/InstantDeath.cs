
using UnityEngine;

public class InstantDeath : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        // 충돌한 오브젝트 또는 부모에서 EntityHealth 찾기
        EntityHealth health = other.GetComponent<EntityHealth>();

        if (health == null)
            health = other.GetComponentInParent<EntityHealth>();

        if (health == null)
            return;

        // 이미 사망한 대상은 무시
        if (health.isDeath)
            return;

        // 즉사 처리
        health.GetDamage(999999f);
    }
}
