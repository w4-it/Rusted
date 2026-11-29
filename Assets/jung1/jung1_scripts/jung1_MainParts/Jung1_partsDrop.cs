using UnityEngine;

public class Jung1_partsDrop : MonoBehaviour
{
    public GameObject[] subParts;



    public void DropEvent(Transform DropPosition)
    {   
        int i = Random.Range(0, 4);
        Instantiate(subParts[i], DropPosition.position, Quaternion.identity);
    }
}
