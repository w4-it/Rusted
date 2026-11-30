using UnityEngine;


public class CustomUICursor : MonoBehaviour
{
    [SerializeField] private RectTransform cursorRect;
    [SerializeField] private Canvas parentCanvas;

    void Start()
    {
        // 기본 하드웨어 커서 숨기기
        Cursor.visible = false;
    }

    void Update()
    {
        // 마우스 좌표를 Canvas 기준 로컬 좌표로 변환
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            Input.mousePosition,
            parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera,
            out Vector2 localPoint
        );

        cursorRect.anchoredPosition = localPoint;
    }

    // 크기 동적 변경이 필요할 때 호출 (예: 1.5f)
    public void SetCursorScale(float scale)
    {
        cursorRect.localScale = Vector3.one * scale;
    }

    void OnApplicationFocus(bool hasFocus)
    {
        // 알트탭 등으로 창을 벗어났다 돌아올 때 기본 커서가 다시 보이는 현상 방지
        if (hasFocus)
        {
            Cursor.visible = false;
        }
    }
}