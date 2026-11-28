#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AnimationSetup
{
    struct ClipDef
    {
        public string suffix;
        public string state;
        public bool loop;
        public float fps;

        public ClipDef(string suffix, string state, bool loop, float fps)
        {
            this.suffix = suffix;
            this.state = state;
            this.loop = loop;
            this.fps = fps;
        }
    }

    static readonly ClipDef[] PlayerClips =
    {
        new ClipDef("Idle", "idle", true, 12f),
        new ClipDef("Walk", "walk", true, 12f),
        new ClipDef("Walk_start", "Walk_start", false, 12f),
        new ClipDef("Walk_stop", "Walk_stop", false, 12f),
        new ClipDef("Jump_start", "Jump_start", false, 12f),
        new ClipDef("Jump_up", "jumpUp", true, 12f),
        new ClipDef("Jump_fall", "jumpDown", true, 12f),
        new ClipDef("Jump_land", "Jump_land", false, 12f),
        new ClipDef("Attack", "Attack", false, 14f),
        new ClipDef("hit", "hit", false, 12f),
        new ClipDef("Dead", "Dead", false, 10f),
    };

    [MenuItem("Tools/Rusted/플레이어 애니메이션 재구성")]
    static void BuildPlayerAnimator()
    {
        string folder = FindFolderContaining("Idle", "Walk", "Attack");

        if (folder == null)
        {
            Report("플레이어 스프라이트 폴더를 찾지 못했습니다.\n" +
                   "Idle / Walk / Attack 시트가 같은 폴더에 있어야 합니다.");
            return;
        }

        string clipFolder = folder + "/Clips";

        if (!AssetDatabase.IsValidFolder(clipFolder))
            AssetDatabase.CreateFolder(folder, "Clips");

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        List<string> missing = new List<string>();

        foreach (ClipDef def in PlayerClips)
        {
            Sprite[] sprites = LoadSprites(folder, def.suffix);

            if (sprites == null || sprites.Length == 0)
            {
                missing.Add(def.suffix);
                continue;
            }

            AnimationClip clip = BuildClip(sprites, def, clipFolder);
            clips[def.state] = clip;
        }

        if (clips.Count == 0)
        {
            Report("만들 수 있는 클립이 없습니다. 시트 슬라이싱을 확인하세요.");
            return;
        }

        string controllerPath = folder + "/Player_New.controller";

        AssetDatabase.DeleteAsset(controllerPath);

        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("isGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("velocityY", AnimatorControllerParameterType.Float);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

        AnimatorControllerParameter speed =
            new AnimatorControllerParameter
            {
                name = "moveSpeed",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            };

        controller.AddParameter(speed);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        Dictionary<string, AnimatorState> states = new Dictionary<string, AnimatorState>();

        float y = 0f;

        foreach (ClipDef def in PlayerClips)
        {
            AnimationClip clip;

            if (!clips.TryGetValue(def.state, out clip))
                continue;

            AnimatorState state = machine.AddState(def.state, new Vector3(260f, y, 0f));
            state.motion = clip;

            states[def.state] = state;
            y += 60f;
        }

        if (states.ContainsKey("walk"))
        {
            states["walk"].speedParameterActive = true;
            states["walk"].speedParameter = "moveSpeed";
        }

        if (states.ContainsKey("idle"))
            machine.defaultState = states["idle"];

        Chain(states, "idle", "Walk_start", Bool("isMoving", true));
        Exit(states, "Walk_start", "walk");
        Chain(states, "walk", "Walk_stop", Bool("isMoving", false));
        Chain(states, "Walk_stop", "walk", Bool("isMoving", true));
        Exit(states, "Walk_stop", "idle");

        AnyTo(machine, states, "Jump_start", Trigger("Jump"));
        Exit(states, "Jump_start", "jumpUp");
        Chain(states, "jumpUp", "jumpDown", Float("velocityY", false, 0f));
        Chain(states, "jumpDown", "Jump_land", Bool("isGrounded", true));
        Exit(states, "Jump_land", "idle");

        AnyTo(machine, states, "Attack", Trigger("Attack"));
        Exit(states, "Attack", "idle");

        AnyTo(machine, states, "hit", Trigger("Hit"));
        Exit(states, "hit", "idle");

        AnyTo(machine, states, "Dead", Trigger("Dead"));

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        PlayerBattle player = Object.FindFirstObjectByType<PlayerBattle>();
        string assigned = "";

        if (player != null)
        {
            Animator animator = player.GetComponent<Animator>();

            if (animator != null)
            {
                Undo.RecordObject(animator, "Assign Player Controller");
                animator.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(animator);
                assigned = "\n플레이어 Animator 에 새 컨트롤러를 연결했습니다.";
            }
        }

        string note = missing.Count > 0
            ? "\n시트를 찾지 못해 건너뛴 것: " + string.Join(", ", missing)
            : "";

        Report("클립 " + clips.Count + "개와 컨트롤러를 만들었습니다." + assigned + note +
               "\n\n저장 위치: " + controllerPath);
    }

    static AnimationClip BuildClip(Sprite[] sprites, ClipDef def, string folder)
    {
        AnimationClip clip = new AnimationClip();
        clip.frameRate = def.fps;

        EditorCurveBinding binding = new EditorCurveBinding
        {
            path = "",
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];

        for (int i = 0; i < sprites.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / def.fps,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = def.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = folder + "/" + def.state + ".anim";

        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);

        return clip;
    }

    static void Chain(
        Dictionary<string, AnimatorState> states,
        string from,
        string to,
        System.Action<AnimatorStateTransition> condition)
    {
        if (!states.ContainsKey(from) || !states.ContainsKey(to))
            return;

        AnimatorStateTransition transition = states[from].AddTransition(states[to]);
        transition.hasExitTime = false;
        transition.duration = 0f;

        condition(transition);
    }

    static void Exit(Dictionary<string, AnimatorState> states, string from, string to)
    {
        if (!states.ContainsKey(from) || !states.ContainsKey(to))
            return;

        AnimatorStateTransition transition = states[from].AddTransition(states[to]);
        transition.hasExitTime = true;
        transition.exitTime = 1f;
        transition.duration = 0f;
    }

    static void AnyTo(
        AnimatorStateMachine machine,
        Dictionary<string, AnimatorState> states,
        string to,
        System.Action<AnimatorStateTransition> condition)
    {
        if (!states.ContainsKey(to))
            return;

        AnimatorStateTransition transition = machine.AddAnyStateTransition(states[to]);
        transition.hasExitTime = false;
        transition.duration = 0f;
        transition.canTransitionToSelf = false;

        condition(transition);
    }

    static System.Action<AnimatorStateTransition> Bool(string name, bool value)
    {
        return t => t.AddCondition(
            value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, name);
    }

    static System.Action<AnimatorStateTransition> Trigger(string name)
    {
        return t => t.AddCondition(AnimatorConditionMode.If, 0f, name);
    }

    static System.Action<AnimatorStateTransition> Float(string name, bool greater, float value)
    {
        return t => t.AddCondition(
            greater ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, value, name);
    }

    static Sprite[] LoadSprites(string folder, string suffix)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);

            int dash = name.LastIndexOf('-');

            if (dash < 0)
                continue;

            if (!string.Equals(name.Substring(dash + 1), suffix,
                    System.StringComparison.OrdinalIgnoreCase))
                continue;

            List<Sprite> sprites = new List<Sprite>();

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                Sprite sprite = asset as Sprite;

                if (sprite != null)
                    sprites.Add(sprite);
            }

            sprites.Sort((a, b) => Index(a.name).CompareTo(Index(b.name)));

            return sprites.ToArray();
        }

        return null;
    }

    static string FindFolderContaining(params string[] suffixes)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);

            int dash = name.LastIndexOf('-');

            if (dash < 0)
                continue;

            string suffix = name.Substring(dash + 1);
            bool wanted = false;

            foreach (string s in suffixes)
            {
                if (string.Equals(s, suffix, System.StringComparison.OrdinalIgnoreCase))
                    wanted = true;
            }

            if (!wanted)
                continue;

            string folder = Path.GetDirectoryName(path).Replace('\\', '/');

            int current;
            counts.TryGetValue(folder, out current);
            counts[folder] = current + 1;
        }

        string best = null;
        int bestCount = 0;

        foreach (KeyValuePair<string, int> pair in counts)
        {
            if (pair.Value > bestCount)
            {
                best = pair.Key;
                bestCount = pair.Value;
            }
        }

        return bestCount >= suffixes.Length ? best : null;
    }

    static int Index(string name)
    {
        int underscore = name.LastIndexOf('_');

        if (underscore < 0 || underscore == name.Length - 1)
            return 0;

        int value;

        return int.TryParse(name.Substring(underscore + 1), out value) ? value : 0;
    }

    static void Report(string message)
    {
        EditorUtility.DisplayDialog("애니메이션 설정", message, "확인");
    }
}
#endif
