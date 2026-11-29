
using UnityEngine;
using UnityEngine.UI;

public class PartSlotUI : MonoBehaviour
{
    public Image icon;

    public void UpdateSlot(PartData data)
    {
        if (data == null)
        {
            icon.enabled = false;
            return;
        }

        icon.enabled = true;
        icon.sprite = data.icon;
    }
}
