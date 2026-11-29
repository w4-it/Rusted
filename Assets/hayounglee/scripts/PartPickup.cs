
using UnityEngine;

public class PartPickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        InventorySystem inventory =
            other.GetComponent<InventorySystem>();

        if (inventory == null) return;

        PartObject part = GetComponent<PartObject>();

        if (part == null) return;

        inventory.GetPart(part);
    }
}
