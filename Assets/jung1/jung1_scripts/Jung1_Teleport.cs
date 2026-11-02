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

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        StartCoroutine(imageRender());
        

    }   


    IEnumerator imageRender()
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
