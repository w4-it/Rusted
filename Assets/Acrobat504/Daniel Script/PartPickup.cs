
using UnityEngine;

namespace Daniel
{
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

        void OnValidate()
        {
            if (!Application.isPlaying)
                ApplyIcon();
        }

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

            if (parts == null)
                return;

            if (!parts.Equip(part))
                return;

            if (pickupEffect != null)
                Instantiate(pickupEffect, transform.position, Quaternion.identity);

            if (destroyOnPickup)
                Destroy(gameObject);
        }
    }
}
