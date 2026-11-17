using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Jung1_Teleport : MonoBehaviour
{
    [SerializeField]
    Vector2 location = new Vector2(-34, 83);
    public Image blackimage;
    public Transform player;
    [SerializeField]
    float speed = 0.05f;
    public Jung1_BackGroundFallow backGroundFallow;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        StartCoroutine(ImageRender());
        

    }   


    IEnumerator ImageRender()
    {

        float currentAlpha = 0.0f;
       

        while(currentAlpha <= 1.0f)
        {
            currentAlpha += Time.deltaTime * speed;

            blackimage.color = new Color(0f, 0f, 0f ,currentAlpha);

            yield return null;
        }

        jung1_playerMove.isMove = false;
        
        yield return new WaitForSeconds(0.5f);
        player.position = location;
        yield return new WaitForSeconds(0.5f);

        if(backGroundFallow != null)
        {
            backGroundFallow.Invoke(nameof(backGroundFallow.SetBasicLocation), 1f);
            Debug.Log("located");
        }

        

        while(currentAlpha > 0.0f)
        {
            currentAlpha -= Time.deltaTime * speed;

            if (currentAlpha < 0)
            currentAlpha = 0.0f;

            blackimage.color = new Color(0f, 0f, 0f ,currentAlpha);

            yield return null;
        }

        jung1_playerMove.isMove = true;

        
        
    }
}
