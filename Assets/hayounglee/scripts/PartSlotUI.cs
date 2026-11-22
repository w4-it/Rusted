using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PartSlotUI : MonoBehaviour
{
    public Image partImage;
    public TMP_Text partNameText;

    public void SetPart(PartData data)
    {
        if (data == null)
        {
            partImage.enabled = false;
            partNameText.text = "";
            return;
        }

        partImage.enabled = true;
        partImage.sprite = data.partSprite;
        partNameText.text = data.partName;
    }
}