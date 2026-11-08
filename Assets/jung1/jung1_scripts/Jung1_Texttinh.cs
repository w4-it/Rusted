using UnityEngine;
using System.Collections;
using TMPro;

public class Jung1_Texttinh : MonoBehaviour
{
    
    public TextMeshProUGUI TMP;
    private Coroutine coroutine;

    public void textting(string text, float speed, float time, bool how)
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }


        coroutine = StartCoroutine(TextingText(text,speed, time, how));
    }


    IEnumerator TextingText(string text, float speed, float time, bool how)
    {
        TMP.text = "";
        foreach(char letter in text.ToCharArray())
        {
            TMP.text += letter;
            yield return new WaitForSeconds(speed);
        }

        yield return new WaitForSeconds(1f);
        if(how)
        TMP.text = "";
    }

    public void ClearText()
    {
        StopCoroutine(coroutine);
        TMP.text = "";
    }

    





}
