#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class HealthUISetup
{
    const string PlayerSheet = "Sheet";
    const string EnemySheet = "2Sheet";
    const string GaugeSprite = "Sprite-0003";

    [MenuItem("Tools/Rusted/플레이어 체력 UI 만들기")]
    static void CreatePlayerHealthUI()
    {
        Sprite[] frames = LoadSheet(PlayerSheet);

        if (frames == null)
            return;

        if (frames.Length < 3)
        {
            Fail(PlayerSheet + " 시트의 스프라이트가 부족합니다. 슬라이싱을 확인하세요.");
            return;
        }

        PlayerBattle player = Object.FindFirstObjectByType<PlayerBattle>();

        if (player == null)
        {
            Fail("씬에서 PlayerBattle 을 찾지 못했습니다.");
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            Fail("씬에 Canvas 가 없습니다. 먼저 Canvas 를 만들어주세요.");
            return;
        }

        GameObject go = new GameObject("PlayerHealth", typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Create Player Health UI");

        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -24f);
        rt.sizeDelta = new Vector2(96f, 96f);

        Image image = go.GetComponent<Image>();
        image.sprite = frames[0];
        image.preserveAspect = true;

        HealthDisplay display = Undo.AddComponent<HealthDisplay>(go);

        Sprite[] levels = Slice(frames, 0, frames.Length - 2);
        Sprite[] blink = Slice(frames, frames.Length - 2, 2);

        Configure(display, player.GetComponent<EntityStat>(), image, null, levels, blink);

        Selection.activeGameObject = go;

        Done("플레이어 체력 UI 를 만들었습니다.\n체력 단계 " + levels.Length +
             "칸 / 점멸 프레임 " + blink.Length + "장");
    }

    [MenuItem("Tools/Rusted/선택한 적에 체력 표시 추가")]
    static void CreateEnemyHealthUI()
    {
        Sprite[] frames = LoadSheet(EnemySheet);

        if (frames == null)
            return;

        if (frames.Length < 3)
        {
            Fail(EnemySheet + " 시트의 스프라이트가 부족합니다. 슬라이싱을 확인하세요.");
            return;
        }

        Sprite[] levels = Slice(frames, 0, frames.Length - 2);
        Sprite[] blink = Slice(frames, frames.Length - 2, 2);

        int created = 0;

        foreach (GameObject selected in Selection.gameObjects)
        {
            EntityStat stat = selected.GetComponent<EntityStat>();

            if (stat == null)
                continue;

            if (selected.GetComponentInChildren<HealthDisplay>() != null)
                continue;

            GameObject go = new GameObject("HealthDisplay", typeof(SpriteRenderer));
            Undo.RegisterCreatedObjectUndo(go, "Create Enemy Health Display");

            go.transform.SetParent(selected.transform, false);
            go.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            go.transform.localScale = Vector3.one * 0.35f;

            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = levels[0];
            renderer.sortingOrder = 50;

            HealthDisplay display = Undo.AddComponent<HealthDisplay>(go);

            Configure(display, stat, null, renderer, levels, blink);

            created++;
        }

        if (created == 0)
        {
            Fail("EntityStat 을 가진 오브젝트를 선택한 뒤 다시 실행하세요.\n" +
                 "이미 체력 표시가 있는 오브젝트는 건너뜁니다.");
            return;
        }

        Done(created + "개의 적에 체력 표시를 추가했습니다.");
    }

    [MenuItem("Tools/Rusted/게이지 칸 이미지 적용")]
    static void ApplyGaugeSprite()
    {
        Sprite[] frames = LoadSheet(GaugeSprite);

        if (frames == null)
            return;

        DashGaugeDisplay gauge = Object.FindFirstObjectByType<DashGaugeDisplay>();

        if (gauge == null)
        {
            Fail("씬에서 DashGaugeDisplay 를 찾지 못했습니다.");
            return;
        }

        SerializedObject so = new SerializedObject(gauge);
        SerializedProperty segments = so.FindProperty("segments");

        if (segments == null || segments.arraySize == 0)
        {
            Fail("DashGaugeDisplay 의 Segments 가 비어 있습니다.");
            return;
        }

        int applied = 0;
        int hidden = 0;

        for (int i = 0; i < segments.arraySize; i++)
        {
            Image target = segments.GetArrayElementAtIndex(i).objectReferenceValue as Image;

            if (target == null)
                continue;

            Undo.RecordObject(target, "Apply Gauge Sprite");

            target.sprite = frames[0];
            target.preserveAspect = true;
            EditorUtility.SetDirty(target);

            applied++;

            if (HideBackground(target.transform.parent, gauge.transform))
                hidden++;
        }

        Done(applied + "개의 게이지 칸에 이미지를 적용했습니다.\n" +
             "뒷배경 이미지 " + hidden + "개를 껐습니다.");
    }

    static bool HideBackground(Transform parent, Transform stopAt)
    {
        if (parent == null || parent == stopAt)
            return false;

        Image background = parent.GetComponent<Image>();

        if (background == null || !background.enabled)
            return false;

        Undo.RecordObject(background, "Hide Gauge Background");

        background.enabled = false;
        EditorUtility.SetDirty(background);

        return true;
    }

    static void Configure(
        HealthDisplay display,
        EntityStat target,
        Image image,
        SpriteRenderer renderer,
        Sprite[] levels,
        Sprite[] blink)
    {
        SerializedObject so = new SerializedObject(display);

        so.FindProperty("target").objectReferenceValue = target;
        so.FindProperty("image").objectReferenceValue = image;
        so.FindProperty("spriteRenderer").objectReferenceValue = renderer;

        WriteArray(so.FindProperty("levelFrames"), levels);
        WriteArray(so.FindProperty("blinkFrames"), blink);

        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(display);
    }

    static void WriteArray(SerializedProperty property, Sprite[] values)
    {
        property.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static Sprite[] Slice(Sprite[] source, int start, int count)
    {
        List<Sprite> list = new List<Sprite>();

        for (int i = start; i < start + count && i < source.Length; i++)
            list.Add(source[i]);

        return list.ToArray();
    }

    static Sprite[] LoadSheet(string fileName)
    {
        string[] guids = AssetDatabase.FindAssets(fileName + " t:Texture2D");

        string path = null;

        foreach (string guid in guids)
        {
            string candidate = AssetDatabase.GUIDToAssetPath(guid);

            if (System.IO.Path.GetFileNameWithoutExtension(candidate) == fileName)
            {
                path = candidate;
                break;
            }
        }

        if (path == null)
        {
            Fail(fileName + ".png 을 프로젝트에서 찾지 못했습니다.");
            return null;
        }

        List<Sprite> sprites = new List<Sprite>();

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            Sprite sprite = asset as Sprite;

            if (sprite != null)
                sprites.Add(sprite);
        }

        if (sprites.Count == 0)
        {
            Fail(path + " 에 잘린 스프라이트가 없습니다.\n" +
                 "Texture Type 을 Sprite, Sprite Mode 를 Multiple 로 두고 리임포트하세요.");
            return null;
        }

        sprites.Sort((a, b) => IndexOf(a.name).CompareTo(IndexOf(b.name)));

        return sprites.ToArray();
    }

    static int IndexOf(string name)
    {
        int underscore = name.LastIndexOf('_');

        if (underscore < 0 || underscore == name.Length - 1)
            return 0;

        int value;

        return int.TryParse(name.Substring(underscore + 1), out value) ? value : 0;
    }

    static void Fail(string message)
    {
        EditorUtility.DisplayDialog("체력 UI 설정", message, "확인");
    }

    static void Done(string message)
    {
        EditorUtility.DisplayDialog("체력 UI 설정", message, "확인");
    }
}
#endif
