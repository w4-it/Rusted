using UnityEngine;
using UnityEngine.InputSystem;

public class Jung1_Button : MonoBehaviour
{   
    public Jung1_Texttinh Textting;
    public bool isButton;
    public GameObject door;
    public bool only1 = true; //ｹｮﾀﾌ ｿｭｷﾈｴﾂﾁ・ｴﾝﾇ逸ﾂﾁ・ﾆﾇｴﾜﾇﾏｴﾂ ｺｯｼ・


    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            isButton = true;
            Textting.textting("\"E\"ｸｦ ｴｭｷｯ ｹｮｿｭｱ・", 0.05f, 0f, false); 
            // ﾇﾔｼ・"ﾃ箙ﾂﾇﾒ ﾅﾘｽｺﾆｮ", ﾇﾑｱﾛﾀﾚｴ・ｼﾒﾈｯﾇﾏｴﾂ ｽﾃｰ｣, ﾀ・ﾎ ｴﾙ ﾃ箙ﾂﾇﾑ ﾈﾄ ｱ箒ﾙｸｮｴﾂ ｽﾃｰ｣, ｱ箒ﾙｸｰ ﾈﾄ ｱﾛﾀﾚ ﾃﾊｱ篳ｭ ﾇﾒｰﾇﾁ・;
        }
    }

    void Update()
    {
        if (isButton && Keyboard.current.eKey.wasPressedThisFrame && only1)
        {
            Textting.textting("ｾ鋙ｱｰ｡ ｹｮﾀﾌ ｿｭｸｮｴﾂ ｼﾒｸｮｰ｡ ｵ鮃ﾈｴﾙ.", 0.05f, 1.5f, true);
            door.SetActive(false);
            only1 = false;
        }
        else if(isButton && Keyboard.current.eKey.wasPressedThisFrame && !only1)
            Textting.textting("ｴ・ﾀﾌｻ・ﾀﾛｵｿﾇﾏﾁ・ｾﾊｴﾂｴﾙ.", 0.05f, 1.5f, true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            Textting.ClearText();
        }
    }



}
