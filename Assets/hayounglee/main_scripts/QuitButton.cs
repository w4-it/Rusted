
using UnityEngine;

public class QuitButton : MonoBehaviour
{
    public Sprite normalSprite; // 기본 이미지
    public Sprite hoverSprite;  // 마우스 오버 이미지

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = normalSprite;
    }

    // 마우스를 올렸을 때
    void OnMouseEnter()
    {
        spriteRenderer.sprite = hoverSprite;
    }

    // 마우스가 벗어났을 때
    void OnMouseExit()
    {
        spriteRenderer.sprite = normalSprite;
    }

    // 클릭했을 때 게임 종료
    void OnMouseDown()
    {
        Debug.Log("게임 종료");

        Application.Quit();
    }
}
