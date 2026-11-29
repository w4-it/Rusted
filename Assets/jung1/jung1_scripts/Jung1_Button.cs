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
                Textting.textting("\"E\"�� ���� ������E", 0.05f, 0f, false);
            // �Լ�E"����� �ؽ�Ʈ", �ѱ��ڴ�E��ȯ�ϴ� �ð�, ��E� �� ����� �� ��ٸ��� �ð�, ��ٸ� �� ���� �ʱ�ȭ �Ұ���E;
        }
    }

    void Update()
    {
        if (isButton && Keyboard.current.eKey.wasPressedThisFrame && only1)
        {
            Textting.textting("���𼱰� ���� ������ �Ҹ��� ��ȴ�.", 0.05f, 1.5f, true);
            door.SetActive(false);
            only1 = false;
            sr.sprite = sp;
            //button[1].SetActive(true);
        }
        else if (isButton && Keyboard.current.eKey.wasPressedThisFrame && !only1)
            Textting.textting("��E�̻�E�۵�����E�ʴ´�.", 0.05f, 1.5f, true);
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
