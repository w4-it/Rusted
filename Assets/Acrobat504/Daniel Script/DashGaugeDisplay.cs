
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DashGaugeDisplay : MonoBehaviour
{
    [SerializeField] private Image[] segments;
    [SerializeField] private bool fillGradually = false;
    [SerializeField] private Color fullColor = new Color(0.4f, 0.85f, 1f);
    [SerializeField] private Color chargingColor = new Color(0.25f, 0.45f, 0.6f);
    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float hideDelay = 2.5f;

    private CanvasGroup canvasGroup;
    private float hideTimer;
    private float targetAlpha;
    private bool isWaitingForFullCharge;
    private float[] lastFill;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        targetAlpha = 0f;

        if (segments == null)
            segments = new Image[0];

        lastFill = new float[segments.Length];

        for (int i = 0; i < segments.Length; i++)
        {
            RectTransform rt = segments[i].rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            lastFill[i] = -1f;
        }
    }

    private void Update()
    {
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

    public void SetGauge(float current, float max)
    {
        if (segments == null || segments.Length == 0 || lastFill == null)
            return;

        float segValue = max / segments.Length;

        for (int i = 0; i < segments.Length; i++)
        {
            float fill = Mathf.Clamp01((current - segValue * i) / segValue);

            if (!fillGradually)
                fill = fill >= 1f ? 1f : 0f;

            if (Mathf.Approximately(fill, lastFill[i]))
                continue;

            lastFill[i] = fill;

            segments[i].rectTransform.anchorMax = new Vector2(fill, 1f);
            segments[i].enabled = fill > 0f;
            segments[i].color = fill >= 1f ? fullColor : chargingColor;
        }
    }
}
