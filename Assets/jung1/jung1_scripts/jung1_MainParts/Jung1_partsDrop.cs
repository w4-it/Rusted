using UnityEngine;

public class Jung1_partsDrop : MonoBehaviour
{
    [Header("보조 파츠")]
    public GameObject[] subPartsInspector;
    public static GameObject[] subParts;

    [Header("주요 파츠")]
    public GameObject[] mainPartsInspector;
    public static GameObject[] mainParts;

    void Awake()
    {
        subParts = subPartsInspector;
        mainParts = mainPartsInspector;
    }

    // 보조 파츠 랜덤 드롭
    public static void DropEvent(Transform DropPosition)
    {
        int i = Random.Range(0, subParts.Length);
        Instantiate(subParts[i], DropPosition.position, Quaternion.identity);
    }

    // 주요 파츠 랜덤 획득
    public static GameObject RandomMainPart()
    {
        int i = Random.Range(0, mainParts.Length);
        return mainParts[i];
    }
}