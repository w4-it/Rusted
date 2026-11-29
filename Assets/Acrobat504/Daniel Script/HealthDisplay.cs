using System.Collections;
using UnityEngine;
using UnityEngine.UI;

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

    private Coroutine routine;
    private int shownHealth;

    public EntityStat Target
    {
        get { return target; }
    }

    public int LevelFrameCount
    {
        get { return levelFrames != null ? levelFrames.Length : 0; }
    }

    private void Awake()
    {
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

        target.OnHealthChanged -= HandleHealthChanged;
    }

    private void Start()
    {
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

    private void Apply(int current)
    {
        int index = FrameIndexFor(current);

        if (index < 0)
            return;

        SetSprite(levelFrames[index]);

        if (hideWhenEmpty)
            SetVisible(current > 0);
    }

    private int FrameIndexFor(int current)
    {
        if (levelFrames == null || levelFrames.Length == 0)
            return -1;

        int last = levelFrames.Length - 1;

        if (target == null || target.maxHealth <= 0)
            return last;

        int max = target.maxHealth;

        if (current <= 0)
            return last;

        if (current >= max)
            return 0;

        if (max <= last)
            return Mathf.Clamp(max - current, 0, last);

        float lost = 1f - (float)current / max;

        return Mathf.Clamp(Mathf.CeilToInt(lost * last), 1, last - 1);
    }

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
