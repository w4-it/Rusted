using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Jung1_NpcTalk : MonoBehaviour
{
    [SerializeField]
    public string[] word =
    {
        "자네 혹시 그거 알고 있나?",
        "하층 구역의 \"전설\"을!",
        "이 거지같은 구역에도 높으신 분들이 탐내는 무기가 있다네",
        "그저 전설일지라도 혹시 모르는 일이지",
        "허허허"
    };
    public Jung1_Texttinh textting;
    public bool isTalk;
    [SerializeField]
    public float wattingTime = 1.5f;
    private Coroutine waitMan;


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
        if(isTalk && Keyboard.current.eKey.wasPressedThisFrame)
        {
            isTalk = false;
            waitMan = StartCoroutine(waitnTalk());
        }
    }

    IEnumerator waitnTalk()
    {

        for (int i = 0; i < word.Length; i++)
        {
            yield return textting.textting(word[i], 0.05f, 0f, false);
            
            yield return new WaitForSeconds(wattingTime);
            textting.ClearText();
        }

        

        
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            if(waitMan != null)
            StopCoroutine(waitMan);

            isTalk = false;
            textting.ClearText();
        }
          
    }
}
