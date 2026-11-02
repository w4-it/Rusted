using UnityEngine;

public class Jung1_Button : MonoBehaviour
{   
    public Jung1_Texttinh Textting;


    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            Textting.textting("'E'를 눌러 문열기", 0.05f);
        }
    }

    void OTriggerExit2D(Collider2D other)
    {
        
    }



}
