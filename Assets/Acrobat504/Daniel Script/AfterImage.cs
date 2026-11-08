using UnityEngine;

public class AfterImage : MonoBehaviour
{
    SpriteRenderer sr;
    Color startColor;
    float fadeTime;
    float timer;

    public void Init(SpriteRenderer source, Color color, float fade)
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        sr.material = source.sharedMaterial;

        transform.position = source.transform.position;
        transform.rotation = source.transform.rotation;
        transform.localScale = source.transform.lossyScale;

        startColor = color;
        fadeTime = fade;
        sr.color = startColor;
    }

    void Update()
    {
        timer += Time.deltaTime;
        float t = timer / fadeTime;

        Color c = startColor;
        c.a = Mathf.Lerp(startColor.a, 0f, t);
        sr.color = c;

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}