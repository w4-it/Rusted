using UnityEngine;

// 스프라이트 여러 장을 순서대로 넘겨 한 번 재생하고 사라지는 이펙트.
// 플레이어 공격 이펙트에 쓰이지만, 프레임만 갈아끼우면 다른 연출에도 그대로 쓸 수 있다.
// Animator를 쓰지 않으므로 프리팹 하나로 가볍게 찍어낼 수 있다.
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
    private float elapsed;     // 재생이 시작된 뒤 흐른 시간
    private Color baseColor;   // 원래 색. 페이드가 끝나고 되돌릴 때 쓴다

    private void Awake()
    {
        render = GetComponent<SpriteRenderer>();
        baseColor = render.color;
    }

    // 활성화될 때마다 처음부터 다시 재생한다.
    // 오브젝트 풀링으로 재사용할 때도 상태가 깨끗하게 초기화된다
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
        // 프레임을 넣지 않았으면 재생할 것이 없으므로 바로 끝낸다
        if (frames == null || frames.Length == 0)
        {
            Finish();
            return;
        }

        elapsed += Time.deltaTime;

        // 흐른 시간에 fps를 곱해 지금 몇 번째 그림을 보여줄지 구한다
        int index = Mathf.FloorToInt(elapsed * fps);

        // 마지막 장을 넘어가면 재생 종료
        if (index >= frames.Length)
        {
            Finish();
            return;
        }

        render.sprite = frames[index];

        // 뒤로 갈수록 투명해지게 만든다
        if (fadeOut)
        {
            float t = 1f - (float)index / frames.Length;
            render.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * t);
        }
    }

    // 재생이 끝났을 때의 처리. 제거하거나 꺼두거나 둘 중 하나
    private void Finish()
    {
        if (destroyOnEnd)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
