
using UnityEngine;

public enum PartType
{
    Main,
    Sub
}

[CreateAssetMenu(fileName = "NewPart", menuName = "Moblis/Part")]
public class PartData : ScriptableObject
{
    public string partName;
    public PartType partType;
    public Sprite icon;
}
