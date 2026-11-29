using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 체력을 이미지 한 장으로 보여주는 컴포넌트.
// 하트를 여러 개 나열하는 대신, 체력에 따라 그림 한 장을 통째로 갈아끼운다.
// UI(Image)와 월드(SpriteRenderer) 양쪽을 지원해서 플레이어와 적이 같이 쓴다.
public class HealthDisplay : MonoBehaviour
{
    [Header("대상 체력")]
    [Tooltip("비워두면 부모에서 자동으로 찾는다.")]
    [SerializeField] private EntityStat target;

    [Header("표시할 이미지")]
    [Tooltip("UI 캔버스를 쓰면 Image, 월드에 띄우면 Sprite Renderer 를 연결한다. 비워두면 자동으로 찾는다.")]
    [SerializeField] private Image image;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("체력 단계 프레임")]
    [Tooltip("0번이 체력 가득, 마지막이 체력 0.\n" +
             "플레이어 시트는 1~6번, 몹 시트는 1~4번을 순서대로 넣는다.")]
    [SerializeField] private Sprite[] levelFrames;

    [Header("피격 점멸 프레임")]
    [Tooltip("피격 시 번갈아 보여줄 프레임.\n" +
             "플레이어 시트는 7, 8번 / 몹 시트는 5, 6번을 넣는다.")]
    [SerializeField] private Sprite[] blinkFrames;

    [Tooltip("점멸을 몇 번 반복할지")]
    [SerializeField, Min(1)] private int blinkCycles = 3;

    [Tooltip("프레임 한 장이 보이는 시간(초)")]
    [SerializeField, Min(0.01f)] private float blinkInterval = 0.06f;

    [Header("체력 0일 때 숨기기")]
    [SerializeField] private bool hideWhenEmpty = false;

    [Header("프레임 대응 방식")]
    [Tooltip("켜면 체력 한 칸이 프레임 한 장에 그대로 대응한다.\n" +
             "11장짜리 다이아 시트 기준 체력 10=0번(주황), 5=5번(노랑), 0=10번(남색).\n" +
             "최대 체력이 파츠로 늘어나도 색이 흔들리지 않는다.\n" +
             "끄면 최대 체력 대비 비율로 환산한다.")]
    [SerializeField] private bool absoluteMapping = true;

    private Coroutine routine;
    private int shownHealth;  // 지금 화면에 반영된 체력

    public EntityStat Target
    {
        get { return target; }
    }

    // 에디터 도구가 maxHealth를 프레임 수에 맞춰줄 때 참조한다
    public int LevelFrameCount
    {
        get { return levelFrames != null ? levelFrames.Length : 0; }
    }

    private void Awake()
    {
        // 연결을 비워뒀으면 알아서 찾는다. 프리팹마다 수동 연결하는 수고를 던다
        if (target == null)
            target = GetComponentInParent<EntityStat>();

        if (image == null)
            image = GetComponent<Image>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (target == null)
            return;

        target.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (target == null)
            return;

        // 꺼질 때 반드시 해제한다. 안 그러면 사라진 UI를 호출하려다 에러가 난다
        target.OnHealthChanged -= HandleHealthChanged;
    }

    private void Start()
    {
        // 대상을 못 찾았으면 매 프레임 헛돌지 않도록 스스로 꺼진다
        if (target == null)
        {
            enabled = false;
            return;
        }

        shownHealth = target.currentHealth;
        Apply(shownHealth);
    }

    private void HandleHealthChanged(int previous, int current)
    {
        // 체력이 줄어든 경우에만 점멸 연출을 거친다. 회복은 즉시 반영
        if (current < previous && blinkFrames != null && blinkFrames.Length > 0)
        {
            if (routine != null)
                StopCoroutine(routine);

            routine = StartCoroutine(HitRoutine(current));
            return;
        }

        shownHealth = current;
        Apply(current);
    }

    // 점멸 프레임을 번갈아 보여준 뒤 줄어든 체력을 반영한다
    private IEnumerator HitRoutine(int newHealth)
    {
        for (int cycle = 0; cycle < blinkCycles; cycle++)
        {
            for (int i = 0; i < blinkFrames.Length; i++)
            {
                SetSprite(blinkFrames[i]);
                yield return new WaitForSeconds(blinkInterval);
            }
        }

        shownHealth = newHealth;
        Apply(newHealth);

        routine = null;
    }

    // 체력값에 맞는 그림으로 교체한다
    private void Apply(int current)
    {
        int index = FrameIndexFor(current);

        if (index < 0)
            return;

        SetSprite(levelFrames[index]);

        if (hideWhenEmpty)
            SetVisible(current > 0);
    }

    // 현재 체력이 몇 번째 프레임에 해당하는지 계산한다
    private int FrameIndexFor(int current)
    {
        if (levelFrames == null || levelFrames.Length == 0)
            return -1;

        int last = levelFrames.Length - 1;

        if (target == null || target.maxHealth <= 0)
            return last;

        // 체력 한 칸 = 프레임 한 장. 마지막 장이 체력 0이므로 뒤에서부터 세어 올라온다.
        // 최대 체력이 5든 10이든 같은 체력이면 항상 같은 그림이 나온다
        if (absoluteMapping)
            return Mathf.Clamp(last - current, 0, last);

        int max = target.maxHealth;

        // 0번(가득)과 마지막(0)은 정확히 그 체력일 때만 나오게 따로 처리한다.
        // 비율로만 계산하면 체력이 1 남았는데 빈 그림이 나오는 일이 생긴다
        if (current <= 0)
            return last;

        if (current >= max)
            return 0;

        // 최대 체력이 프레임 수보다 적거나 같으면 한 칸당 한 장씩 정확히 대응시킨다
        if (max <= last)
            return Mathf.Clamp(max - current, 0, last);

        // 체력이 프레임 수보다 많으면 비율로 환산한다.
        // 올림을 쓰는 이유는 조금이라도 깎였으면 그림이 바로 바뀌게 하기 위해서다
        float lost = 1f - (float)current / max;

        return Mathf.Clamp(Mathf.CeilToInt(lost * last), 1, last - 1);
    }

    // UI든 월드든 연결되어 있는 쪽에 그림을 넣는다
    private void SetSprite(Sprite sprite)
    {
        if (sprite == null)
            return;

        if (image != null)
            image.sprite = sprite;

        if (spriteRenderer != null)
            spriteRenderer.sprite = sprite;
    }

    private void SetVisible(bool value)
    {
        if (image != null)
            image.enabled = value;

        if (spriteRenderer != null)
            spriteRenderer.enabled = value;
    }
}
