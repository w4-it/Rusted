using UnityEngine;

public enum PartType
{
    Main,
    Sub
}

[CreateAssetMenu(fileName = "NewPart", menuName = "Parts/Part Data")]
public class PartData : ScriptableObject
{
    public string partName;
    public PartType partType;
    public Sprite partSprite;

    [Header("바닥에 떨어질 때 사용할 프리팹")]
    public GameObject dropPrefab;
}