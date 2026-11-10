using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class jung1_trail : MonoBehaviour
{
    public Transform endPosition;
    public Transform StartPosition;
    [SerializeField]
    public float speed = 7f;
    public bool IsMove = false;
    private bool isQuitting;
    [SerializeField]
    public float waitTime = 1.5f;/*
    [SerializeField]
    public bool isLevering;
    public Collider2D lever;
    public Jung1_Texttinh texttinh;
    public bool[] isStore;*/
    //아직 코드 구상중 오류 아님. 지우지 마세요!
    

    void FixedUpdate()
    {
        if(!IsMove)
        StartCoroutine(MoveTrail(waitTime/*, isLevering*/));
    } //아직 코드 구상중 오류 아님. 지우지 마세요!

    private void OnApplicationQuit()
    {
    isQuitting = true;
    }


    IEnumerator MoveTrail(float time/*, bool trigger*/)
    { //아직 코드 구상중 오류 아님. 지우지 마세요!

        IsMove = true;
        
        


        while(transform.position != endPosition.position)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                endPosition.position,
                speed * Time.deltaTime
            );

            yield return null;
        }
        
        yield return new WaitForSeconds(time);
        

        while(transform.position != StartPosition.position)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                StartPosition.position,
                speed * Time.deltaTime
            );

            yield return null;
            
        }


        yield return new WaitForSeconds(time);

        IsMove = false;

    }



    void OnDrawGizmos()
    {
        if (endPosition != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(endPosition.position, new Vector2(1f,1f));
        }

        if (StartPosition != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(StartPosition.position, new Vector2(1f,1f));
        }
    }

    /*void Update()
    {
        if(isLevering && Keyboard.current.eKey.wasPressedThisFrame)
        {
            texttinh.ClearText();
            texttinh.textting("곧 내려옵니다....", 0.25f, 3f, true);
        }
    }*/
    //아직 코드 구상중 오류 아님. 지우지 마세요!

    void OnTriggerEnter2D(Collider2D other)
    {   
        /*if(other == lever && other.CompareTag("Player"))
        {
            isLevering = true;
            texttinh.textting("\"E\"를 눌러 레버 당기기.", 0.05f, 0f, false);
        } 
        else */if (other.CompareTag("Player")) 
        other.transform.SetParent(transform);
    }//아직 코드 구상중 오류 아님. 지우지 마세요!

    void OnTriggerExit2D(Collider2D other)
    {   
        /*if(other == lever && other.CompareTag("Player"))
        {
            isLevering = false;
            texttinh.ClearText();
        }
        else */if (other.CompareTag("Player"))
        {
            if(!isQuitting)
            other.transform.SetParent(null);
        }
    }//아직 코드 구상중 오류 아님. 지우지 마세요!




}
