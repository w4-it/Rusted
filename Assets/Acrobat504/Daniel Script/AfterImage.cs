
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(SpriteRenderer))]
public class AfterImage : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;

    public void Init(
        SpriteRenderer source,
        Color color,
        float duration,
        Material solidMaterial)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        spriteRenderer.sprite = source.sprite;
        spriteRenderer.flipX = source.flipX;
        spriteRenderer.flipY = source.flipY;

        spriteRenderer.sortingLayerID = source.sortingLayerID;
        spriteRenderer.sortingOrder = source.sortingOrder - 1;

        // 단색 전용 머티리얼 적용
        spriteRenderer.sharedMaterial = solidMaterial;

        // 잔상 색상 지정
        spriteRenderer.color = color;

        transform.position = source.transform.position;
        transform.rotation = source.transform.rotation;
        transform.localScale = source.transform.lossyScale;

        StartCoroutine(Fade(duration));
    }

    private IEnumerator Fade(float duration)
    {
        Color startColor = spriteRenderer.color;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float alpha = 1f - Mathf.Clamp01(elapsed / duration);

            spriteRenderer.color = new Color(
                startColor.r,
                startColor.g,
                startColor.b,
                startColor.a * alpha
            );

            yield return null;
        }

        Destroy(gameObject);
    }
}
