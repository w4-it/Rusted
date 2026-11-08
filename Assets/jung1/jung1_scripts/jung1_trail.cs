using UnityEngine;
using System.Collections;
using Unity.VisualScripting;

public class jung1_trail : MonoBehaviour
{
    public Transform endPosition;
    public Transform StartPosition;
    [SerializeField]
    public float speed = 7f;
    public bool IsMove = false;
    private bool isQuitting;
    

    void FixedUpdate()
    {
        if(!IsMove)
        StartCoroutine(MoveTrail());
    }

    private void OnApplicationQuit()
    {
    isQuitting = true;
    }


    IEnumerator MoveTrail()
    {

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
        
        yield return new WaitForSeconds(1.5f);
        

        while(transform.position != StartPosition.position)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                StartPosition.position,
                speed * Time.deltaTime
            );

            yield return null;
            
        }


        yield return new WaitForSeconds(1.5f);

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



    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        other.transform.SetParent(transform);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if(!isQuitting)
            other.transform.SetParent(null);
        }
    }




}
