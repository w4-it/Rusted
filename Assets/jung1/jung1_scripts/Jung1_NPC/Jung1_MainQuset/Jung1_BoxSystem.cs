using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Jung1_BoxSystem : MonoBehaviour
{
    
    public Jung1_Texttinh texttinh;
    public bool selected;
    public bool only1;



    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            texttinh.ClearText();
            texttinh.textting("\"E\"를 눌러 획득하기.", 0.05f, 0f, false);
            selected = true;
        }

    }

    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            if(Jung1_mainPartsQuest1.QuestObject)
            {
                selected = false;
                texttinh.ClearText();
                texttinh.textting("거리가 멀어서 취소되었습니다.", 0.05f, 1.5f, true); 
            }
        }

    }

    void Update()
    {
        if(selected && !only1 && Keyboard.current.eKey.wasPressedThisFrame)
        {   
            selected = false;
            Jung1_mainPartsQuest1.QuestObject = false;
            Goodjob();
        }

    }



    public void Goodjob()
    {
        texttinh.ClearText();
        StartCoroutine(wait());
        GetComponent<SpriteRenderer>().enabled = false;
        GetComponent<Collider2D>().enabled = false;
    }

    IEnumerator wait()
    {
        yield return texttinh.textting("상자를 찾았습니다!", 0.05f, 1.5f, true );
        texttinh.ClearText();
        texttinh.textting("다시 주인에게 돌려주러 가세요.", 0.05f, 1.5f, true);

        Jung1_mainPartsQuest1.QuestClear = true;
        Debug.Log("clear");
    }




}
