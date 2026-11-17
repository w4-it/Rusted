
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DashGaugeDisplay : MonoBehaviour
{
    [SerializeField] private Slider gaugeSlider;
    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float hideDelay = 2.5f;

    private CanvasGroup canvasGroup;
    private float hideTimer;
    private float targetAlpha;
    private bool isWaitingForFullCharge;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        targetAlpha = 0f;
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
        if (gaugeSlider == null)
            return;

        gaugeSlider.maxValue = max;
        gaugeSlider.value = current;
    }
}
