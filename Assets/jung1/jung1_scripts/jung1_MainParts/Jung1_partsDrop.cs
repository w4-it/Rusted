using UnityEngine;

public class Jung1_partsDrop : MonoBehaviour
{
    
    [SerializeField]
    public GameObject[] subPartsInspector;

    public static GameObject[] subParts;


    void Awake()
    {
        subParts = subPartsInspector;
    }


    public static void DropEvent(Transform DropPosition)
    {   
        int i = Random.Range(0, 4);
        Instantiate(subParts[i], DropPosition.position, Quaternion.identity);
    }
}
