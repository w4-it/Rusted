
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

    [SerializeField] private bool fillGradually = false;
    [SerializeField] private Color fullColor = new Color(0.4f, 0.85f, 1f);
    [SerializeField] private Color chargingColor = new Color(0.25f, 0.45f, 0.6f);
    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float hideDelay = 2.5f;

    private CanvasGroup canvasGroup;
    private float hideTimer;
    private float targetAlpha;
    private bool isWaitingForFullCharge;

    private readonly List<Image> active = new();
    private readonly List<float> lastFill = new();
    private readonly List<GameObject> spawned = new();

    private int segmentCount = -1;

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
        if (alwaysVisible)
        {
            isWaitingForFullCharge = false;
            targetAlpha = 1f;
        }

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

    public void StartRecharge()
    {
        isWaitingForFullCharge = false;
        targetAlpha = 1f;
    }

    public void FullCharge()
    {
        if (isWaitingForFullCharge)
            return;

        isWaitingForFullCharge = true;
        hideTimer = hideDelay;
    }

    public void SetSegmentCount(int count)
    {
        count = Mathf.Max(1, count);

        if (count == segmentCount)
            return;

        segmentCount = count;

        if (UseDynamic)
            BuildDynamic(count);
        else
            BuildFromFixed(count);

        lastFill.Clear();

        for (int i = 0; i < active.Count; i++)
            lastFill.Add(-1f);
    }

    private void BuildDynamic(int count)
    {
        while (spawned.Count < count)
        {
            GameObject item = Instantiate(segmentPrefab, segmentParent);
            item.SetActive(true);
            spawned.Add(item);
        }

        for (int i = 0; i < spawned.Count; i++)
            spawned[i].SetActive(i < count);

        active.Clear();

        for (int i = 0; i < count; i++)
        {
            Image image = spawned[i].GetComponent<Image>();

            if (image == null)
                image = spawned[i].GetComponentInChildren<Image>();

            if (image == null)
                continue;

            SetupFillImage(image);
            active.Add(image);
        }
    }

    private void BuildFromFixed(int count)
    {
        if (segments.Length == 0)
            return;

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

    private void SetupFillImage(Image image)
    {
        RectTransform rt = image.rectTransform;

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public void SetGauge(float current, float max)
    {
        if (active.Count == 0 || max <= 0f)
            return;

        float segValue = max / active.Count;

        for (int i = 0; i < active.Count; i++)
        {
            float fill = Mathf.Clamp01((current - segValue * i) / segValue);

            if (!fillGradually)
                fill = fill >= 1f ? 1f : 0f;

            if (Mathf.Approximately(fill, lastFill[i]))
                continue;

            lastFill[i] = fill;

            active[i].rectTransform.anchorMax = new Vector2(fill, 1f);
            active[i].enabled = fill > 0f;
            active[i].color = fill >= 1f ? fullColor : chargingColor;
        }
    }
}
