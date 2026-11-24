using UnityEngine;

public class Jung1_QuestItemAppear : MonoBehaviour
{
    public bool only1;
    public Transform[] location;
    public GameObject box;
    public Transform boxT;
    public Jung1_Texttinh texttinh;

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        for(int i = 0; i < location.Length ; i++)
        {   
            if(location[i] != null)
            Gizmos.DrawWireCube(location[i].position, new Vector2(1f,1f));
        }
    }


    void Update()
    {
        if(Jung1_mainPartsQuest1.QuestObject && !only1)
        {
            only1 = true;
            texttinh.ClearText();
            texttinh.textting("아래로 내려가 상자를 찾으세요!", 0.05f, 2f, true);
            RandomLocationItem();
            box.SetActive(true);
        }
        
    }

    

    void RandomLocationItem()
    {
        int i = Random.Range(0, 2);

        switch (i)
        {
            case 0: boxT.position = location[0].position; break;
            case 1: boxT.position = location[1].position; break;
        }
    }






}
