using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Jung1_mainPartsQuest1 : MonoBehaviour
{
    public Jung1_Texttinh textting;
    public bool isTalk;
    public bool inQuest;
    public bool only1 = true;
        
    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            textting.ClearText();
            isTalk = true;
            textting.textting("\"E\"를 눌러 대화하기.", 0.05f, 0f, false);
        }
    }

    void Update()
    {
        if(Keyboard.current.eKey.wasPressedThisFrame && isTalk && only1)
        {
            inQuest = true;
            only1 = false;
            textting.textting("퀘스트 내용", 0.05f, 1.5f, true);

        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            isTalk = false;
            textting.ClearText();

            if(inQuest)
            {
                only1 = false;
                inQuest = false;
                textting.textting("거리가 멀어 퀘스트가 취소 되었습니다.", 0.05f, 1.5f, true);
            }
        }
    }


}
