using UnityEngine;

public class Jung1_MainQuet1 : MonoBehaviour
{
    
    public bool start = true;
    [SerializeField]
    public Vector3[] loaction;


    void Update()
    {
        if (Jung1_mainPartsQuest1.QuestObject && start)
        {
            start = false;
            RandomLocationItem();
        }
    }

    void RandomLocationItem()
    {
        int i = Random.Range(1, 2);

        switch (i)
        {
            case 1: transform.position = loaction[0]; break;

            case 2: transform.position = loaction[1];break;
        }

        gameObject.SetActive(true);
    }


}
