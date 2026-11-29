using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class AttackEffect : MonoBehaviour
{
    [Header("재생할 프레임")]
    [SerializeField] private Sprite[] frames;

    [Tooltip("초당 프레임 수")]
    [SerializeField, Min(1f)] private float fps = 18f;

    [Tooltip("끝나면 오브젝트를 제거한다. 끄면 비활성화만 한다.")]
    [SerializeField] private bool destroyOnEnd = true;

    [Header("페이드")]
    [Tooltip("마지막 프레임에서 투명해지며 사라진다.")]
    [SerializeField] private bool fadeOut = false;

    private SpriteRenderer render;
    private float elapsed;
    private Color baseColor;

    private void Awake()
    {
        render = GetComponent<SpriteRenderer>();
        baseColor = render.color;
    }

    private void OnEnable()
    {
        elapsed = 0f;

        if (render != null)
            render.color = baseColor;

        if (frames != null && frames.Length > 0)
            render.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0)
        {
            Finish();
            return;
        }

        elapsed += Time.deltaTime;

        int index = Mathf.FloorToInt(elapsed * fps);

        if (index >= frames.Length)
        {
            Finish();
            return;
        }

        render.sprite = frames[index];

        if (fadeOut)
        {
            float t = 1f - (float)index / frames.Length;
            render.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * t);
        }
    }

    private void Finish()
    {
        if (destroyOnEnd)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
