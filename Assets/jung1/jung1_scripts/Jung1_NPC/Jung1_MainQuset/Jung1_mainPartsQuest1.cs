using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Jung1_mainPartsQuest1 : MonoBehaviour
{
    public Jung1_Texttinh textting;
    public bool isTalk;
    public bool inQuest;
    public bool inClear;
    public bool only1 = true;
    public static bool QuestObject;
    public static bool QuestClear;
    public string[] Mainword =
    {
        "오! 젊은이 잘됐구만",
        "내 자네에게 부탁하나 하겠네",
        "내가 어떤 물건을 잃어버려선 말이지",
        "혹시 자네가 찾아줄 수 있나?",
        "찾는다면 내가 꼭 사례하겠네"
    };

    public string[] Endword =
    {
      "음 잘가져왔어",
      "이 소중한 상자를 왜 너한테 주는지 궁금해?",
      ". . .",
      "나는 너가 여기 뭐하러 왔는지 알고 있어",
      "걱정마 난 니 편이니까.",
      "계속 앞으로 향해 가",
      "이게 도움이 될꺼야."  
    };

    [SerializeField]
    public float waittingTime = 2f;
    private Coroutine wait;
    public bool twice;


    void Start()
    {
        QuestObject = false;
        inQuest = false;
    }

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

        if(!isTalk) return;

        if(Keyboard.current.eKey.wasPressedThisFrame && isTalk && only1 && !QuestClear && !twice)
        {
            Debug.Log("발동");
            inQuest = true;
            only1 = false;
            wait = StartCoroutine(mainQuestStart());
        }

        if(twice && Keyboard.current.eKey.wasPressedThisFrame)
        {
            textting.ClearText();
            textting.textting("지금은 바빠서 좀 가줬으면 하는데?", 0.05f, 1.5f, true);
        }

        if(QuestClear && Keyboard.current.eKey.wasPressedThisFrame && isTalk)
        {
            inClear = true;
            wait = StartCoroutine(mainQuestEnd());
        }
    }


    IEnumerator mainQuestStart()
    {
        for(int i = 0; i < Mainword.Length; i++)
        {
            
            yield return textting.textting(Mainword[i], 0.05f, 1.5f, true);
    
            //yield return new WaitForSeconds(waittingTime);
            textting.ClearText();
        }

        yield return new WaitForSeconds(0.5f);
        QuestObject = true;


    }

    IEnumerator mainQuestEnd()
    {
        for(int i = 0; i < Endword.Length; i++)
        {

            if(i == 3) textting.colorChange(2);
            if(i == 4) textting.colorChange(0);
            //0 -> 하얀색, 1 -> 검은색, 2 -> 빨간색

            if(i == 2)
            {
                yield return textting.textting(Endword[i], 0.5f, 2.5f, true);
            }
            else yield return textting.textting(Endword[i], 0.05f, 1.5f, true);

            
            
            

            //yield return new WaitForSeconds(waittingTime);
            textting.ClearText();
        }

        yield return new WaitForSeconds(0.5f);
        QuestClear = false;
        twice = true;
    }






    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {

            isTalk = false;

            if(!QuestObject)
            textting.ClearText();

            if(wait != null)
            wait = null;

            if(inQuest && !QuestObject && !inClear)
            {
                only1 = true;
                inQuest = false;
                textting.ClearText();
                textting.textting("거리가 멀어 퀘스트가 취소 되었습니다.", 0.05f, 1.5f, true);
            }

            if(inClear && QuestClear)
            {
                inClear = false;
                textting.ClearText();
                textting.textting("거리가 멀어 대화가 취소 되었습니다.", 0.05f, 1.5f, true);
            }
        }
    }


}
