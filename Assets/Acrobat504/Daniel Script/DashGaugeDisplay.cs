
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DashGaugeDisplay : MonoBehaviour
{
    [SerializeField] private Slider gaugeSlider;
    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float hideDelay = 1.5f;

    private CanvasGroup canvasGroup;
    private float hideTimer;
    private float targetAlpha;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        targetAlpha = 0f;
    }

    private void Update()
    {
        if (hideTimer > 0f)
        {
            hideTimer -= Time.deltaTime;
        }
        else
        {
            targetAlpha = 0f;
        }

        canvasGroup.alpha = Mathf.MoveTowards(
            canvasGroup.alpha,
            targetAlpha,
            fadeSpeed * Time.deltaTime
        );
    }

    public void Show()
    {
        targetAlpha = 1f;
        hideTimer = hideDelay;
    }

    public void KeepVisible()
    {
        targetAlpha = 1f;
        hideTimer = hideDelay;
    }

    public void SetGauge(float current, float max)
    {
        if (gaugeSlider == null)
            return;

        gaugeSlider.maxValue = max;
        gaugeSlider.value = current;
    }
}
