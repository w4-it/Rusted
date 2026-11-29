using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class Jung1_Texttinh : MonoBehaviour
{
    
    public TextMeshProUGUI TMP;
    private Coroutine coroutine;

    public Coroutine textting(string text, float speed, float time, bool how)
    {
        //함수(문자열, 입력되는 속도, 뒤에 기다릴 시간, 끝난 후 지울지 여부)
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }


        coroutine = StartCoroutine(TextingText(text,speed, time, how));

        return coroutine;
    }


    IEnumerator TextingText(string text, float speed, float time, bool how)
    {
        TMP.text = "";
        foreach(char letter in text.ToCharArray())
        {
            TMP.text += letter;
            yield return new WaitForSeconds(speed);
        }

        yield return new WaitForSeconds(time);
        if(how)
        TMP.text = "";
    }

    public void ClearText()
    {   
        if(coroutine != null)
        {
            StopCoroutine(coroutine);
            TMP.text = "";
        }
    }

    public void colorChange(int num)
    {
        switch(num)
        {
            case 0: TMP.color = Color.white; break;
            case 1: TMP.color = Color.black; break;
            case 2: TMP.color = Color.red; break;
        }
    }

    





}
