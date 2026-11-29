#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// 돌진(대시) 이펙트를 한 번에 세팅해주는 에디터 도구.
// 스프라이트 시트 자르기, 프리팹 만들기, PlayerBattle 연결까지 전부 처리한다.
// 메뉴에서 한 번 실행하면 끝이고, 다시 실행해도 이미 만들어진 것은 재사용한다.
public static class DashEffectSetup
{
    // 잘라낼 스프라이트 시트 이름 (확장자 제외)
    const string SheetName = "돌진 공격 이펙트";

    // 만들어질 프리팹 이름
    const string PrefabName = "PlayerDashEffect";

    // 한 프레임의 크기(픽셀). 2880 x 960 시트를 가로로 3등분한다
    const int CellSize = 960;

    [MenuItem("Tools/Rusted/돌진 이펙트 세팅")]
    public static void Run()
    {
        List<string> log = new List<string>();

        string texturePath = SpriteSheetSlicer.FindTexture(SheetName);

        if (texturePath == null)
        {
            EditorUtility.DisplayDialog(
                "돌진 이펙트 세팅",
                "스프라이트 시트를 찾지 못했습니다: " + SheetName,
                "확인"
            );

            return;
        }

        int count = SpriteSheetSlicer.Slice(texturePath, SheetName, CellSize, 100f);

        log.Add("스프라이트 시트를 " + count + "등분했습니다.");

        GameObject prefab = BuildPrefab(texturePath, log);

        if (prefab != null)
            Assign(prefab, log);

        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "돌진 이펙트 세팅",
            string.Join("\n", log),
            "확인"
        );
    }

    // 잘라낸 스프라이트로 이펙트 프리팹을 만든다
    static GameObject BuildPrefab(string texturePath, List<string> log)
    {
        string folder = Path.GetDirectoryName(texturePath).Replace('\\', '/');
        string prefabPath = folder + "/" + PrefabName + ".prefab";

        List<Sprite> sprites = SpriteSheetSlicer.LoadSprites(texturePath);

        if (sprites.Count == 0)
        {
            log.Add("자른 스프라이트를 찾지 못했습니다.");
            return null;
        }

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        // 이미 만들어둔 것이 있으면 프레임만 새로 채워 넣는다
        if (existing != null)
        {
            AttackEffect old = existing.GetComponent<AttackEffect>();

            if (old != null)
            {
                FillFrames(old, sprites);
                log.Add("기존 프리팹의 프레임을 갱신했습니다.");
            }

            return existing;
        }

        GameObject go = new GameObject(PrefabName);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprites[0];

        // 플레이어보다 앞에 그려지도록 정렬 순서를 올린다
        renderer.sortingOrder = 20;

        AttackEffect effect = go.AddComponent<AttackEffect>();

        FillFrames(effect, sprites);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);

        log.Add("프리팹 생성: " + prefabPath + " (프레임 " + sprites.Count + "장)");

        return prefab;
    }

    // 이펙트 컴포넌트에 프레임과 재생 설정을 넣는다
    static void FillFrames(AttackEffect effect, List<Sprite> sprites)
    {
        SerializedObject so = new SerializedObject(effect);

        SerializedProperty frames = so.FindProperty("frames");
        frames.arraySize = sprites.Count;

        for (int i = 0; i < sprites.Count; i++)
            frames.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];

        // 3프레임짜리 짧은 연출이라 빠르게 지나가도록 재생 속도를 올린다
        SerializedProperty fps = so.FindProperty("fps");

        if (fps != null)
            fps.floatValue = 20f;

        // 마지막에 흩어지며 사라지는 그림이라 페이드를 같이 넣는다
        SerializedProperty fade = so.FindProperty("fadeOut");

        if (fade != null)
            fade.boolValue = true;

        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(effect);
    }

    // 씬에 있는 플레이어의 Dash Effect Prefab 칸에 연결한다
    static void Assign(GameObject prefab, List<string> log)
    {
        PlayerBattle player = Object.FindFirstObjectByType<PlayerBattle>();

        if (player == null)
        {
            log.Add("씬에서 PlayerBattle 을 찾지 못했습니다.");
            return;
        }

        SerializedObject so = new SerializedObject(player);
        SerializedProperty prop = so.FindProperty("dashEffectPrefab");

        if (prop == null)
            return;

        // 이미 다른 것을 넣어뒀다면 덮어쓰지 않는다
        if (prop.objectReferenceValue != null)
        {
            log.Add("이미 다른 프리팹이 연결되어 있어 그대로 두었습니다.");
            return;
        }

        prop.objectReferenceValue = prefab;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(player);

        log.Add("PlayerBattle 에 돌진 이펙트를 연결했습니다.");
    }
}
#endif
