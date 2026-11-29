
using UnityEngine;

namespace Daniel
{
    // 맵에 놓아두고 플레이어가 닿으면 파츠를 주워가게 하는 컴포넌트.
    // 어떤 파츠인지는 Part 칸에 에셋을 넣어 정한다.
    [RequireComponent(typeof(Collider2D))]
    public class PartPickup : MonoBehaviour
    {
        [SerializeField] private PartData part;

        [Tooltip("획득 시 오브젝트 제거")]
        [SerializeField] private bool destroyOnPickup = true;

        [Tooltip("획득 시 생성할 이펙트 (선택)")]
        [SerializeField] private GameObject pickupEffect;

        [Tooltip("파츠의 아이콘을 이 오브젝트 스프라이트로 자동 적용")]
        [SerializeField] private bool useIconAsSprite = true;

        // 컴포넌트를 처음 붙일 때 콜라이더를 트리거로 바꿔준다.
        // 트리거가 아니면 플레이어가 통과하지 못하고 벽처럼 막힌다
        void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();

            if (col != null)
                col.isTrigger = true;
        }

        void Start()
        {
            ApplyIcon();
        }

        // 에디터에서 값을 바꿀 때마다 그림을 갱신해서, 실행하지 않아도 씬에서 바로 보이게 한다
        void OnValidate()
        {
            if (!Application.isPlaying)
                ApplyIcon();
        }

        // 파츠에 지정된 아이콘을 이 오브젝트의 그림으로 쓴다
        void ApplyIcon()
        {
            if (!useIconAsSprite || part == null || part.icon == null)
                return;

            SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();

            if (renderer != null)
                renderer.sprite = part.icon;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (part == null)
                return;

            PlayerParts parts = other.GetComponentInParent<PlayerParts>();

            // 플레이어가 아니면 무시한다
            if (parts == null)
                return;

            // 슬롯이 꽉 차는 등으로 장착에 실패하면 아이템을 그대로 남겨둔다
            if (!parts.Equip(part))
                return;

            if (pickupEffect != null)
                Instantiate(pickupEffect, transform.position, Quaternion.identity);

            if (destroyOnPickup)
                Destroy(gameObject);
        }
    }
}
