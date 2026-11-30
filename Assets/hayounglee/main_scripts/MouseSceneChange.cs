
using UnityEngine;
using UnityEngine.SceneManagement;

public class MouseSceneChange : MonoBehaviour
{
    public Sprite normalSprite;  // 기본 이미지
    public Sprite hoverSprite;   // 마우스를 올렸을 때 이미지

    public string nextSceneName; // 이동할 씬 이름

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = normalSprite;
    }

    // 마우스가 오브젝트에 닿았을 때
    void OnMouseEnter()
    {
        spriteRenderer.sprite = hoverSprite;
    }

    // 마우스가 오브젝트에서 벗어났을 때
    void OnMouseExit()
    {
        spriteRenderer.sprite = normalSprite;
    }

    // 마우스로 클릭했을 때
    void OnMouseDown()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
