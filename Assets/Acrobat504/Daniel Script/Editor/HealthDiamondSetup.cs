#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 새 체력 다이아 시트를 잘라서 플레이어 체력 표시에 연결하는 에디터 도구.
// 시트 구성은 0~10번이 체력 단계, 11번이 빈 칸, 12번이 빨간색이다.
public static class HealthDiamondSetup
{
    const string SheetName = "체력 다이아";

    // 한 프레임의 크기(픽셀). 4160 x 320 시트를 가로로 13등분한다
    const int CellSize = 320;

    // 체력 단계로 쓸 프레임 수 (0~10번)
    const int LevelCount = 11;

    // 플레이어 기본 최대 체력. 나머지 칸은 파츠로 늘어났을 때 주황색으로 채워진다
    const int BaseMaxHealth = 5;

    [MenuItem("Tools/Rusted/체력 다이아 세팅")]
    public static void Run()
    {
        List<string> log = new List<string>();

        string texturePath = SpriteSheetSlicer.FindTexture(SheetName);

        if (texturePath == null)
        {
            EditorUtility.DisplayDialog(
                "체력 다이아 세팅",
                "스프라이트 시트를 찾지 못했습니다: " + SheetName,
                "확인"
            );

            return;
        }

        int count = SpriteSheetSlicer.Slice(texturePath, SheetName, CellSize, 100f);

        log.Add("스프라이트 시트를 " + count + "등분했습니다.");

        List<Sprite> sprites = SpriteSheetSlicer.LoadSprites(texturePath);

        if (sprites.Count < 13)
            log.Add("프레임이 13장이어야 하는데 " + sprites.Count + "장만 찾았습니다.");
        else
            Assign(sprites, log);

        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "체력 다이아 세팅",
            string.Join("\n", log),
            "확인"
        );
    }

    // 플레이어 체력 표시에 프레임을 넣는다
    static void Assign(List<Sprite> sprites, List<string> log)
    {
        PlayerBattle player = Object.FindFirstObjectByType<PlayerBattle>();

        if (player == null)
        {
            log.Add("씬에서 PlayerBattle 을 찾지 못했습니다.");
            return;
        }

        EntityStat stat = player.GetComponent<EntityStat>();

        if (stat == null)
            return;

        HealthDisplay display = null;

        // 플레이어를 가리키고 있는 체력 표시를 찾는다
        foreach (HealthDisplay candidate in Object.FindObjectsByType<HealthDisplay>(FindObjectsInactive.Include))
        {
            if (candidate.Target == stat)
            {
                display = candidate;
                break;
            }
        }

        if (display == null)
        {
            log.Add("플레이어 HealthDisplay 를 찾지 못했습니다.");
            return;
        }

        SerializedObject so = new SerializedObject(display);

        // 0~10번을 체력 단계로 넣는다
        SerializedProperty levels = so.FindProperty("levelFrames");
        levels.arraySize = LevelCount;

        for (int i = 0; i < LevelCount; i++)
            levels.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];

        // 12번(빨강)과 11번(빈 칸)을 번갈아 보여줘 피격 점멸을 만든다
        SerializedProperty blinks = so.FindProperty("blinkFrames");
        blinks.arraySize = 2;
        blinks.GetArrayElementAtIndex(0).objectReferenceValue = sprites[12];
        blinks.GetArrayElementAtIndex(1).objectReferenceValue = sprites[11];

        // 체력 한 칸이 프레임 한 장에 대응하도록 맞춘다
        SerializedProperty absolute = so.FindProperty("absoluteMapping");

        if (absolute != null)
            absolute.boolValue = true;

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(display);

        log.Add("체력 프레임 11장과 점멸 2장을 연결했습니다.");

        // 기본 최대 체력을 5로 맞춘다. 파츠로 늘어난 만큼 주황색 구간이 올라온다
        if (stat.maxHealth != BaseMaxHealth)
        {
            Undo.RecordObject(stat, "Set Max Health");

            stat.maxHealth = BaseMaxHealth;
            stat.currentHealth = BaseMaxHealth;

            EditorUtility.SetDirty(stat);

            log.Add("플레이어 최대 체력을 " + BaseMaxHealth + " 로 맞췄습니다.");
        }
    }
}
#endif
