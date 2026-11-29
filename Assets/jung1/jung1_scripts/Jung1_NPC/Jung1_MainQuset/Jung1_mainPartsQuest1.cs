using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Jung1_mainPartsQuest1 : MonoBehaviour
{
    public Jung1_Texttinh textting;
    public bool isTalk;
    public bool inQuest;
    public bool only1 = true;
    public static bool QuestObject;
    public string[] Mainword =
    {
        "오! 젊은이 잘됐구만",
        "내 자네에게 부탁하나 하겠네",
        "내가 어떤 물건을 잃어버려선 말이지",
        "혹시 자네가 찾아줄 수 있나?",
        "찾는다면 내가 꼭 사례하겠네"
    };

    [SerializeField]
    public float waittingTime = 2f;
    private Coroutine wait;
        
    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            isTalk = true;
            textting.ClearText();
            textting.textting("\"E\"를 눌러 대화하기.", 0.05f, 0f, false);
            
        }
    }

    void Update()
    {
        if(Keyboard.current.eKey.wasPressedThisFrame && isTalk && only1)
        {
            inQuest = true;
            only1 = false;
            wait = StartCoroutine(mainQuestStart());

        }
    }


    IEnumerator mainQuestStart()
    {
        for(int i = 0; i < Mainword.Length; i++)
        {
            yield return textting.textting(Mainword[i], 0.05f, 1.5f, true);

            yield return new WaitForSeconds(waittingTime);
            textting.ClearText();
        }


        QuestObject = true;


    }






    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            isTalk = false;
            textting.ClearText();

            if(wait != null)
            wait = null;

            if(inQuest && !QuestObject)
            {
                only1 = true;
                inQuest = false;
                textting.textting("거리가 멀어 퀘스트가 취소 되었습니다.", 0.05f, 1.5f, true);
            }
        }
    }


}
