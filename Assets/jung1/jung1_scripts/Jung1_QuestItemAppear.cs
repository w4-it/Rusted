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
        if (Jung1_mainPartsQuest1.QuestObject && !only1)
        {
            only1 = true;

            texttinh.ClearText();
            texttinh.textting("주요 파츠를 획득했습니다!", 0.05f, 2f, true);

            // 랜덤 위치 설정
            RandomLocationItem();

            // 상자 활성화
            box.SetActive(true);

            // 플레이어 인벤토리 가져오기
            InventorySystem inventory =
                FindObjectOfType<InventorySystem>();

            if (inventory != null)
            {
                // 주요 파츠 랜덤 선택
                GameObject randomPart =
                    Jung1_partsDrop.RandomMainPart();

                // 파츠 오브젝트 생성
                GameObject newPart =
                    Instantiate(randomPart);

                // 인벤토리에 등록
                PartObject part = newPart.GetComponent<PartObject>();

                if (part != null)
                {
                    inventory.GetPart(part);
                }
                else
                {
                    Destroy(newPart);
                    Debug.LogError("주요 파츠에 PartObject가 없습니다.");
                }
            }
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
