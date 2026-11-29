#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// 스프라이트 시트를 일정한 크기로 잘라주는 공용 도구.
// 임포터 설정 변경과 자르기를 반드시 두 번에 나눠서 처리한다.
// 한 번에 하면 데이터 프로바이더가 Apply 할 때 자기가 들고 있던 옛 설정으로
// 먼저 바꿔둔 값을 덮어써서, 압축 설정이 무시되거나 자른 결과가 통째로 사라진다.
public static class SpriteSheetSlicer
{
    // 이름이 일치하는 텍스처를 프로젝트 전체에서 찾는다
    public static string FindTexture(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path) == name)
                return path;
        }

        return null;
    }

    // 시트를 가로로 cellSize 씩 잘라낸다. 잘라낸 칸 수를 돌려준다
    public static int Slice(string texturePath, string baseName, int cellSize, float pixelsPerUnit)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

        if (texture == null)
            return 0;

        int width = texture.width;
        int height = texture.height;

        int count = Mathf.Max(1, width / cellSize);

        // 1단계: 임포트 설정만 먼저 맞추고 다시 읽어들인다
        ApplySettings(texturePath, width, height, pixelsPerUnit);

        // 2단계: 설정이 반영된 뒤에 새 임포터를 받아와서 자른다
        return ApplyRects(texturePath, baseName, cellSize, count, height);
    }

    static void ApplySettings(string texturePath, int width, int height, float pixelsPerUnit)
    {
        TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;

        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = pixelsPerUnit;

        // 픽셀 아트가 흐려지지 않도록 점 필터와 무압축을 쓴다
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;

        // 기본값 2048 로는 가로가 긴 시트가 축소되어 들어온다.
        // 원본 크기를 담을 수 있는 가장 작은 한도를 골라준다
        int longest = Mathf.Max(width, height);

        if (longest > 4096)
            importer.maxTextureSize = 8192;
        else if (longest > 2048)
            importer.maxTextureSize = 4096;
        else
            importer.maxTextureSize = 2048;

        importer.SaveAndReimport();
    }

    static int ApplyRects(string texturePath, string baseName, int cellSize, int count, int height)
    {
        // 다시 읽어들인 뒤라 이전 임포터 참조는 쓸 수 없다. 새로 받아온다
        TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;

        if (importer == null)
            return 0;

        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();

        ISpriteEditorDataProvider provider =
            factories.GetSpriteEditorDataProviderFromObject(importer);

        provider.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

        for (int i = 0; i < count; i++)
        {
            SpriteRect rect = new SpriteRect();

            rect.name = baseName + "_" + i;
            rect.rect = new Rect(i * cellSize, 0f, cellSize, height);

            // 칸 크기가 모두 같으므로 가운데 기준으로 잡으면 프레임이 바뀌어도 그림이 흔들리지 않는다
            rect.alignment = SpriteAlignment.Center;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.spriteID = GUID.Generate();

            rects.Add(rect);
            pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
        }

        provider.SetSpriteRects(rects.ToArray());

        // 이름과 내부 ID를 짝지어둬야 다시 임포트해도 참조가 끊기지 않는다
        ISpriteNameFileIdDataProvider nameProvider =
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>();

        if (nameProvider != null)
            nameProvider.SetNameFileIdPairs(pairs);

        provider.Apply();

        importer.SaveAndReimport();

        return count;
    }

    // 잘라낸 스프라이트를 이름 뒤 번호 순서대로 가져온다
    public static List<Sprite> LoadSprites(string texturePath)
    {
        List<Sprite> sprites = new List<Sprite>();

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(texturePath))
        {
            Sprite sprite = asset as Sprite;

            if (sprite != null)
                sprites.Add(sprite);
        }

        sprites.Sort((a, b) => Index(a.name).CompareTo(Index(b.name)));

        return sprites;
    }

    // "이름_3" 형태에서 뒤의 숫자만 뽑아낸다
    public static int Index(string name)
    {
        int underscore = name.LastIndexOf('_');

        if (underscore < 0 || underscore == name.Length - 1)
            return 0;

        int value;

        return int.TryParse(name.Substring(underscore + 1), out value) ? value : 0;
    }
}
#endif
