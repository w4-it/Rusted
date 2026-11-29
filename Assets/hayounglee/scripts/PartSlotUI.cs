
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PartSlotUI : MonoBehaviour
{
    public Image icon;
    public TMP_Text partName;

    public void UpdateSlot(PartData data)
    {
        if (data == null)
        {
            icon.enabled = false;
            partName.text = "EMPTY";
            return;
        }

        icon.enabled = true;
        icon.sprite = data.icon;
        partName.text = data.partName;
    }
}
