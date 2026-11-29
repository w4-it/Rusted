using UnityEngine;
using System.Collections;
using Unity.Cinemachine;


public class Jung1_CameraSize : MonoBehaviour
{
    public CinemachineCamera MainCamera;
    //public Camera MainCamera;
    private static bool inside;
    [SerializeField]
    public float speed = 1f;
    public float targetSize = 15f;
    private Coroutine wait;
    public float currentCameraSize = 7f;


    void OnTriggerEnter2D(Collider2D other)
    {
        
        if (!other.CompareTag("Player")) return;
        currentCameraSize = MainCamera.Lens.OrthographicSize;


        if (other.CompareTag("Player") && !inside)
        {   


            if (wait != null)
            {
                StopCoroutine(wait);
                wait = null;
            }

            wait = StartCoroutine(sizeControll(currentCameraSize, 15f));
            inside = true;
        }
        else if (other.CompareTag("Player") && inside)
        {   

            if (wait != null)
            {
                StopCoroutine(wait);
                wait = null;
            }


            wait = StartCoroutine(sizeControll(currentCameraSize, 7f));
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
            MainCamera.Lens.OrthographicSize = Mathf.Lerp
            (start,
            target,
            time / speed);

            

            yield return null;
        
        }

        MainCamera.Lens.OrthographicSize = target;
    }
}
