using UnityEngine;
using UnityEngine.InputSystem;

public class Jung1_Button : MonoBehaviour
{
    public Jung1_Texttinh Textting;
    public bool isButton;
    public GameObject door;
    public bool only1 = true; //���� ���ȴ���E��������E�Ǵ��ϴ� ����E
    public SpriteRenderer sr;
    public Sprite sp;



    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isButton = true;
            if (only1)
                Textting.textting("\"E\"를 눌러 레버 당기기.", 0.05f, 0f, false);
            // �Լ�E"����� �ؽ�Ʈ", �ѱ��ڴ�E��ȯ�ϴ� �ð�, ��E� �� ����� �� ��ٸ��� �ð�, ��ٸ� �� ���� �ʱ�ȭ �Ұ���E;
        }
    }

    void Update()
    {
        if (isButton && Keyboard.current.eKey.wasPressedThisFrame && only1)
        {
            Textting.textting("어디선가 문이 열리는 소리가 들린다.", 0.05f, 1.5f, true);
            door.SetActive(false);
            only1 = false;
            sr.sprite = sp;
            //button[1].SetActive(true);
        }
        else if (isButton && Keyboard.current.eKey.wasPressedThisFrame && !only1)
            Textting.textting("더이상 당길 필요가 없다.", 0.05f, 1.5f, true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isButton = false;
            Textting.ClearText();
        }
    }



}
