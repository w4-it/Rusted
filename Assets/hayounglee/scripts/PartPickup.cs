using UnityEngine;

public class PartPickup : MonoBehaviour
{
    public PartData partData;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        UpdateVisual();
    }

    public void SetData(PartData data)
    {
        partData = data;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (partData != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = partData.partSprite;
        }
    }
}