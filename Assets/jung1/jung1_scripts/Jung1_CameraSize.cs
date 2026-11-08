using UnityEngine;
using System.Collections;


public class Jung1_CameraSize : MonoBehaviour
{
    public Camera MainCamera;
    private bool inside;
    [SerializeField]
    public int cameraSize = 10;
    public float speed = 1f;


    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !inside)
        {
            StartCoroutine(sizeControll(5f, 10f));
            inside = true;
        }
        else if (other.CompareTag("Player") && inside)
        {
            StartCoroutine(sizeControll(10f, 5f));
            inside = false;
            Debug.Log("Undetected");
        }
    }


    IEnumerator sizeControll(float start, float target)
    { 
         
        float time = 0f;


        while(time < speed)
        {   
            time += Time.deltaTime;
            MainCamera.orthographicSize = Mathf.Lerp
            (start,
            target,
            time / speed);

            yield return null;
        
        }

        MainCamera.orthographicSize = target;
    }
}
