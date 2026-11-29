#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class FeedbackSetup
{
    const string EffectSheet = "플레이어 공격 이펙트";
    const string EffectPrefabName = "PlayerAttackEffect";

    [MenuItem("Tools/Rusted/피드백 반영 설정 적용")]
    static void Apply()
    {
        List<string> log = new List<string>();

        ApplyHealth(log);
        ApplyEliteBurst(log);
        ApplyAttackEffect(log);

        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "피드백 설정",
            log.Count > 0 ? string.Join("\n", log) : "변경할 것이 없습니다.",
            "확인");
    }

    static void ApplyHealth(List<string> log)
    {
        foreach (EntityStat stat in Object.FindObjectsByType<EntityStat>(FindObjectsSortMode.None))
        {
            HealthDisplay display = FindDisplayFor(stat);

            int steps = display != null ? display.LevelFrameCount - 1 : 0;

            if (steps <= 0)
                continue;

            if (stat.maxHealth == steps)
                continue;

            Undo.RecordObject(stat, "Apply Max Health");

            log.Add(stat.name + " : Max Health " + stat.maxHealth + " -> " + steps);

            stat.maxHealth = steps;
            stat.currentHealth = steps;

            EditorUtility.SetDirty(stat);
        }
    }

    static HealthDisplay FindDisplayFor(EntityStat stat)
    {
        foreach (HealthDisplay display in Object.FindObjectsByType<HealthDisplay>(FindObjectsSortMode.None))
        {
            if (display.Target == stat)
                return display;
        }

        return null;
    }

    static void ApplyEliteBurst(List<string> log)
    {
        foreach (RangedEnemyController enemy in
                 Object.FindObjectsByType<RangedEnemyController>(FindObjectsSortMode.None))
        {
            if (!enemy.name.ToLowerInvariant().Contains("elite"))
                continue;

            SerializedObject so = new SerializedObject(enemy);

            SerializedProperty burst = so.FindProperty("burstCount");
            SerializedProperty interval = so.FindProperty("burstInterval");
            SerializedProperty fireTime = so.FindProperty("fireTime");

            if (burst == null)
                continue;

            if (burst.intValue == 3)
                continue;

            burst.intValue = 3;

            if (interval != null)
                interval.floatValue = 0.1f;

            if (fireTime != null && fireTime.floatValue < 0.6f)
                fireTime.floatValue = 0.6f;

            so.ApplyModifiedProperties();

            log.Add(enemy.name + " : 3점사 설정 (Burst Count 3)");
        }
    }

    static void ApplyAttackEffect(List<string> log)
    {
        PlayerBattle player = Object.FindFirstObjectByType<PlayerBattle>();

        if (player == null)
            return;

        SerializedObject so = new SerializedObject(player);
        SerializedProperty prop = so.FindProperty("attackEffectPrefab");

        if (prop == null || prop.objectReferenceValue != null)
            return;

        GameObject prefab = BuildEffectPrefab(log);

        if (prefab == null)
            return;

        prop.objectReferenceValue = prefab;
        so.ApplyModifiedProperties();

        log.Add("플레이어 공격 이펙트 프리팹을 연결했습니다.");
    }

    static GameObject BuildEffectPrefab(List<string> log)
    {
        string texturePath = null;

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path) == EffectSheet)
            {
                texturePath = path;
                break;
            }
        }

        if (texturePath == null)
        {
            log.Add("공격 이펙트 시트를 찾지 못했습니다: " + EffectSheet);
            return null;
        }

        List<Sprite> sprites = new List<Sprite>();

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(texturePath))
        {
            Sprite sprite = asset as Sprite;

            if (sprite != null)
                sprites.Add(sprite);
        }

        if (sprites.Count == 0)
        {
            log.Add("공격 이펙트 시트가 슬라이싱되어 있지 않습니다.");
            return null;
        }

        sprites.Sort((a, b) => Index(a.name).CompareTo(Index(b.name)));

        string folder = Path.GetDirectoryName(texturePath).Replace('\\', '/');
        string prefabPath = folder + "/" + EffectPrefabName + ".prefab";

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (existing != null)
            return existing;

        GameObject go = new GameObject(EffectPrefabName);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprites[0];
        renderer.sortingOrder = 20;

        AttackEffect effect = go.AddComponent<AttackEffect>();

        SerializedObject so = new SerializedObject(effect);
        SerializedProperty frames = so.FindProperty("frames");

        frames.arraySize = sprites.Count;

        for (int i = 0; i < sprites.Count; i++)
            frames.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];

        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);

        log.Add("공격 이펙트 프리팹 생성: " + prefabPath + " (프레임 " + sprites.Count + "장)");

        return prefab;
    }

    static int Index(string name)
    {
        int underscore = name.LastIndexOf('_');

        if (underscore < 0 || underscore == name.Length - 1)
            return 0;

        int value;

        return int.TryParse(name.Substring(underscore + 1), out value) ? value : 0;
    }
}
#endif
