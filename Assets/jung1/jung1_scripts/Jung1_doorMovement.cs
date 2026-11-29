using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class Jung1_doorMovement : MonoBehaviour
{
    [SerializeField]
    public Transform target;
    public Transform door;
    [SerializeField]
    public float speed = 5f;
    private Coroutine wait;
    public bool isClick;
    public bool only1;
    public SpriteRenderer sr;
    public Sprite sp;


    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            Debug.Log("detected");
            isClick = true;
        }
    }

    void Update()
    {
        if(!only1 && isClick && Keyboard.current.eKey.wasPressedThisFrame)
        {
            sr.sprite = sp;
            DoorActive();
            only1 = true;
        }
    }


    public void DoorActive()
    {
        if(wait != null)
        {
            StopCoroutine(wait);
            wait = null;
        }

        wait = StartCoroutine(Doormove());
    }

    IEnumerator Doormove()
    {
        while(door.position != target.position)
        {
            door.position = Vector3.MoveTowards(
                door.position,
                target.position,
                speed * Time.deltaTime
            );

            yield return null;
        }
    }



}
