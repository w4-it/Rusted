
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    [Header("현재 장착 파츠")]
    public PartObject mainPart;
    public PartObject subPart1;
    public PartObject subPart2;

    [Header("UI")]
    public PartSlotUI mainSlot;
    public PartSlotUI subSlot1;
    public PartSlotUI subSlot2;

    // 파츠 획득
    public void GetPart(PartObject newPart)
    {
        if (newPart == null) return;

        PartData data = newPart.partData;

        if (data == null) return;

        switch (data.partType)
        {
            case PartType.Main:
                ReplaceMainPart(newPart);
                break;

            case PartType.Sub:
                ReplaceSubPart(newPart);
                break;
        }
    }

    // 메인 파츠 교체
    void ReplaceMainPart(PartObject newPart)
    {
        if (mainPart != null)
        {
            mainPart.gameObject.SetActive(true);
        }

        mainPart = newPart;

        mainPart.gameObject.SetActive(false);

        RefreshUI();
    }

    // 서브 파츠 교체
    void ReplaceSubPart(PartObject newPart)
    {
        if (subPart1 == null)
        {
            subPart1 = newPart;
        }
        else if (subPart2 == null)
        {
            subPart2 = newPart;
        }
        else
        {
            subPart1.gameObject.SetActive(true);
            subPart1 = newPart;
        }

        newPart.gameObject.SetActive(false);

        RefreshUI();
    }

    void RefreshUI()
    {
        mainSlot.UpdateSlot(
            mainPart != null ? mainPart.partData : null
        );

        subSlot1.UpdateSlot(
            subPart1 != null ? subPart1.partData : null
        );

        subSlot2.UpdateSlot(
            subPart2 != null ? subPart2.partData : null
        );
    }
}
