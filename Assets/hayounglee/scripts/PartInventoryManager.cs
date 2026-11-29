using UnityEngine;

public class PartInventoryManager : MonoBehaviour
{
    [Header("슬롯 UI")]
    public PartSlotUI mainSlotUI;
    public PartSlotUI subSlot1UI;
    public PartSlotUI subSlot2UI;

    [Header("현재 장착된 파츠")]
    public PartData mainPart;
    public PartData subPart1;
    public PartData subPart2;

    [Header("파츠 드롭 위치")]
    public Transform playerTransform;

    public void EquipMain(PartData newPart, Vector3 dropPosition)
    {
        DropPart(mainPart, dropPosition);

        mainPart = newPart;
        mainSlotUI.SetPart(mainPart);
    }

    public void EquipSub(int slotNumber, PartData newPart, Vector3 dropPosition)
    {
        if (slotNumber == 1)
        {
            DropPart(subPart1, dropPosition);

            subPart1 = newPart;
            subSlot1UI.SetPart(subPart1);
        }
        else if (slotNumber == 2)
        {
            DropPart(subPart2, dropPosition);

            subPart2 = newPart;
            subSlot2UI.SetPart(subPart2);
        }
    }

    private void DropPart(PartData oldPart, Vector3 dropPosition)
    {
        if (oldPart == null)
            return;

        if (oldPart.dropPrefab == null)
        {
            Debug.LogWarning(oldPart.partName + "의 Drop Prefab이 지정되지 않았습니다.");
            return;
        }

        GameObject droppedObject = Instantiate(
            oldPart.dropPrefab,
            dropPosition,
            Quaternion.identity
        );

        PartPickup pickup = droppedObject.GetComponent<PartPickup>();

        if (pickup != null)
        {
            pickup.SetData(oldPart);
        }
        else
        {
            Debug.LogWarning("Drop Prefab에 PartPickup이 없습니다.");
        }
    }
}