using UnityEngine;
using UnityEngine.InputSystem;

public class Jung1_Button : MonoBehaviour
{   
    public Jung1_Texttinh Textting;
    public bool isButton;
    public GameObject door;
    public bool only1 = true; //문이 열렸는지 닫혔는지 판단하는 변수
    public SpriteRenderer sr;
    public Sprite sp;


    
    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            isButton = true;
            if(only1)
            Textting.textting("\"E\"를 눌러 문열기", 0.05f, 0f, false); 
            // 함수("출력할 텍스트", 한글자당 소환하는 시간, 전부 다 출력한 후 기다리는 시간, 기다린 후 글자 초기화 할건지);
        }
    }

    void Update()
    {
        if (isButton && Keyboard.current.eKey.wasPressedThisFrame && only1)
        {
            Textting.textting("어디선가 문이 열리는 소리가 들렸다.", 0.05f, 1.5f, true);
            door.SetActive(false);
            only1 = false;
            sr.sprite = sp;
            //button[1].SetActive(true);
        }
        else if(isButton && Keyboard.current.eKey.wasPressedThisFrame && !only1)
            Textting.textting("더 이상 작동하지 않는다.", 0.05f, 1.5f, true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            isButton = false;
            Textting.ClearText();
        }
    }



}
