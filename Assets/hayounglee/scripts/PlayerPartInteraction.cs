using UnityEngine;

public class PlayerPartInteraction : MonoBehaviour
{
    public PartInventoryManager inventoryManager;

    private PartPickup nearbyPart;
    private PartPickup waitingPart;

    private bool selectingSubSlot = false;

    private void Update()
    {
        if (selectingSubSlot)
        {
            SelectSubSlot();
            return;
        }

        if (nearbyPart == null)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            StartPickup();
        }
    }

    private void StartPickup()
    {
        if (nearbyPart == null || nearbyPart.partData == null)
            return;

        PartData data = nearbyPart.partData;

        if (data.partType == PartType.Main)
        {
            inventoryManager.EquipMain(
                data,
                nearbyPart.transform.position
            );

            Destroy(nearbyPart.gameObject);
            nearbyPart = null;
        }
        else
        {
            waitingPart = nearbyPart;
            selectingSubSlot = true;

            Debug.Log("교체할 서브 파츠 슬롯을 선택하세요. (1 또는 2)");
        }
    }

    private void SelectSubSlot()
    {
        if (waitingPart == null)
        {
            CancelSelection();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            EquipSelectedSubPart(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            EquipSelectedSubPart(2);
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelSelection();
        }
    }

    private void EquipSelectedSubPart(int slotNumber)
    {
        PartData data = waitingPart.partData;

        inventoryManager.EquipSub(
            slotNumber,
            data,
            waitingPart.transform.position
        );

        Destroy(waitingPart.gameObject);

        if (nearbyPart == waitingPart)
            nearbyPart = null;

        waitingPart = null;
        selectingSubSlot = false;
    }

    private void CancelSelection()
    {
        waitingPart = null;
        selectingSubSlot = false;

        Debug.Log("파츠 교체가 취소되었습니다.");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PartPickup pickup = other.GetComponent<PartPickup>();

        if (pickup != null)
        {
            nearbyPart = pickup;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PartPickup pickup = other.GetComponent<PartPickup>();

        if (pickup != null && nearbyPart == pickup)
        {
            nearbyPart = null;
        }
    }
}