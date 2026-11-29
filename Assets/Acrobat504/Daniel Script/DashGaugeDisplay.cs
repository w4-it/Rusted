
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 대시와 2단 점프에 쓰이는 행동 게이지를 칸 단위로 보여주는 UI.
// 칸 수는 파츠로 늘어날 수 있어서, 미리 만들어둔 칸을 켜고 끄거나 실시간으로 만들어 쓴다.
[RequireComponent(typeof(CanvasGroup))]
public class DashGaugeDisplay : MonoBehaviour
{
    [Header("고정 배치 모드 - 미리 만들어 둔 칸 이미지들")]
    [Tooltip("여기에 넣어둔 칸 중 현재 최대 칸 수만큼만 켜진다. " +
             "파츠로 칸이 늘어날 수 있다면 늘어날 최대치만큼 미리 만들어 두세요.")]
    [SerializeField] private Image[] segments;

    [Header("동적 생성 모드 (선택)")]
    [Tooltip("설정하면 고정 배치 대신 칸을 실시간으로 만들어 쓴다. " +
             "Segment Parent 에는 Horizontal Layout Group 을 붙여두는 것을 권장.")]
    [SerializeField] private GameObject segmentPrefab;
    [SerializeField] private RectTransform segmentParent;

    [Header("표시 설정")]
    [Tooltip("켜면 게이지가 항상 보인다. 꺼두면 사용하거나 충전할 때만 나타난다.")]
    [SerializeField] private bool alwaysVisible = true;

    [SerializeField] private bool fillGradually = false;  // 칸이 조금씩 차오를지, 꽉 찰 때만 켜질지
    [SerializeField] private Color fullColor = new Color(0.4f, 0.85f, 1f);
    [SerializeField] private Color chargingColor = new Color(0.25f, 0.45f, 0.6f);
    [SerializeField] private float fadeSpeed = 4f;   // 나타나고 사라지는 속도
    [SerializeField] private float hideDelay = 2.5f; // 다 차고 나서 사라지기까지의 시간(초)

    private CanvasGroup canvasGroup;
    private float hideTimer;
    private float targetAlpha;
    private bool isWaitingForFullCharge;

    private readonly List<Image> active = new();     // 지금 쓰고 있는 칸들
    private readonly List<float> lastFill = new();   // 칸마다 마지막으로 그린 값. 같은 값이면 다시 안 그린다
    private readonly List<GameObject> spawned = new();

    private int segmentCount = -1;

    // 프리팹과 부모가 둘 다 지정되어 있으면 실시간 생성 모드로 동작한다
    private bool UseDynamic
    {
        get { return segmentPrefab != null && segmentParent != null; }
    }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = alwaysVisible ? 1f : 0f;
        targetAlpha = canvasGroup.alpha;

        if (segments == null)
            segments = new Image[0];

        SetSegmentCount(UseDynamic ? 1 : Mathf.Max(1, segments.Length));
    }

    private void Update()
    {
        // 항상 보이기가 켜져 있으면 숨기는 로직을 전부 무시한다
        if (alwaysVisible)
        {
            isWaitingForFullCharge = false;
            targetAlpha = 1f;
        }

        // 다 충전된 뒤 일정 시간이 지나면 서서히 사라진다
        if (isWaitingForFullCharge)
        {
            if (hideTimer > 0f)
                hideTimer -= Time.deltaTime;
            else
            {
                isWaitingForFullCharge = false;
                targetAlpha = 0f;
            }
        }

        // 목표 투명도까지 부드럽게 따라간다
        canvasGroup.alpha = Mathf.MoveTowards(
            canvasGroup.alpha,
            targetAlpha,
            fadeSpeed * Time.deltaTime
        );
    }

    public void Show()
    {
        isWaitingForFullCharge = false;
        targetAlpha = 1f;
    }

    public void KeepVisible()
    {
        isWaitingForFullCharge = false;
        targetAlpha = 1f;
    }

    // 충전이 시작되면 다시 보여준다
    public void StartRecharge()
    {
        isWaitingForFullCharge = false;
        targetAlpha = 1f;
    }

    // 다 충전되었을 때 호출. 바로 숨기지 않고 잠시 보여준 뒤 사라진다
    public void FullCharge()
    {
        if (isWaitingForFullCharge)
            return;

        isWaitingForFullCharge = true;
        hideTimer = hideDelay;
    }

    // 게이지 칸 수를 정한다. 파츠로 칸이 늘어나면 여기가 다시 불린다
    public void SetSegmentCount(int count)
    {
        count = Mathf.Max(1, count);

        // 칸 수가 그대로면 다시 만들 필요가 없다
        if (count == segmentCount)
            return;

        segmentCount = count;

        if (UseDynamic)
            BuildDynamic(count);
        else
            BuildFromFixed(count);

        // -1 은 아직 한 번도 안 그렸다는 표시라, 다음 갱신에서 반드시 다시 그려진다
        lastFill.Clear();

        for (int i = 0; i < active.Count; i++)
            lastFill.Add(-1f);
    }

    // 칸을 실시간으로 만들어 쓰는 방식
    private void BuildDynamic(int count)
    {
        // 모자라면 새로 만든다. 한 번 만든 것은 버리지 않고 재사용한다
        while (spawned.Count < count)
        {
            GameObject item = Instantiate(segmentPrefab, segmentParent);
            item.SetActive(true);
            spawned.Add(item);
        }

        // 필요한 개수만 켜고 나머지는 꺼둔다
        for (int i = 0; i < spawned.Count; i++)
            spawned[i].SetActive(i < count);

        active.Clear();

        for (int i = 0; i < count; i++)
        {
            Image image = spawned[i].GetComponent<Image>();

            // 프리팹 본체에 없으면 자식에서 찾는다
            if (image == null)
                image = spawned[i].GetComponentInChildren<Image>();

            if (image == null)
                continue;

            SetupFillImage(image);
            active.Add(image);
        }
    }

    // 미리 만들어둔 칸들 중에서 필요한 만큼만 켜는 방식
    private void BuildFromFixed(int count)
    {
        if (segments.Length == 0)
            return;

        // 준비해둔 칸보다 더 많이 필요하면 경고하고 있는 만큼만 쓴다
        if (count > segments.Length)
        {
            Debug.LogWarning(
                "[DashGaugeDisplay] Required segment count (" + count + ") " +
                "exceeds the assigned segment images (" + segments.Length + ")."
            );

            count = segments.Length;
        }

        active.Clear();

        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i] == null)
                continue;

            bool use = i < count;

            segments[i].gameObject.SetActive(use);

            if (!use)
                continue;

            SetupFillImage(segments[i]);
            active.Add(segments[i]);
        }
    }

    // 칸 이미지가 부모 영역을 꽉 채우도록 맞춘다.
    // 이래야 아래에서 anchorMax 를 줄여 차오르는 정도를 표현할 수 있다
    private void SetupFillImage(Image image)
    {
        RectTransform rt = image.rectTransform;

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // 현재 게이지 값을 칸에 반영한다
    public void SetGauge(float current, float max)
    {
        if (active.Count == 0 || max <= 0f)
            return;

        // 칸 하나가 담당하는 양
        float segValue = max / active.Count;

        for (int i = 0; i < active.Count; i++)
        {
            // 이 칸이 얼마나 찼는지를 0~1 로 구한다
            float fill = Mathf.Clamp01((current - segValue * i) / segValue);

            // 조금씩 차오르는 연출을 끄면 꽉 찬 칸만 보여준다
            if (!fillGradually)
                fill = fill >= 1f ? 1f : 0f;

            // 지난번과 같으면 건드리지 않는다. 매 프레임 UI 를 다시 그리지 않기 위해서다
            if (Mathf.Approximately(fill, lastFill[i]))
                continue;

            lastFill[i] = fill;

            active[i].rectTransform.anchorMax = new Vector2(fill, 1f);
            active[i].enabled = fill > 0f;
            active[i].color = fill >= 1f ? fullColor : chargingColor;
        }
    }
}
