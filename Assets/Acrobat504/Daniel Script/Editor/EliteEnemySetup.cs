#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class EliteEnemySetup
{
    [MenuItem("Tools/Rusted/엘리트몹 씬에 추가")]
    static void CreateElite()
    {
        AnimatorController controller = Selection.activeObject as AnimatorController;

        if (controller == null)
        {
            Report("Project 창에서 엘리트몹 Animator Controller 를 선택한 뒤 다시 실행하세요.");
            return;
        }

        RangedEnemyController source = Object.FindFirstObjectByType<RangedEnemyController>();

        if (source == null)
        {
            Report("씬에서 기준이 될 원거리 적을 찾지 못했습니다.\n" +
                   "RangedEnemyController 가 붙은 적이 하나는 있어야 합니다.");
            return;
        }

        GameObject clone = Object.Instantiate(source.gameObject);
        clone.name = "EliteEnemy";

        Undo.RegisterCreatedObjectUndo(clone, "Create Elite Enemy");

        clone.transform.SetParent(source.transform.parent, false);
        clone.transform.position = source.transform.position + new Vector3(4f, 0f, 0f);

        Animator animator = clone.GetComponent<Animator>();

        if (animator != null)
            animator.runtimeAnimatorController = controller;

        List<string> stateNames = CollectStates(controller);

        if (stateNames.Count == 0)
        {
            Report("선택한 컨트롤러에 상태가 없습니다.");
            return;
        }

        RangedEnemyController ranged = clone.GetComponent<RangedEnemyController>();

        SerializedObject so = new SerializedObject(ranged);

        Assign(so, "idleState", Match(stateNames, "idle"));
        Assign(so, "aimStartState", MatchAimStart(stateNames));
        Assign(so, "aimingState", MatchAiming(stateNames));
        Assign(so, "fireState", Match(stateNames, "fire", "shoot"));
        Assign(so, "hitState", Match(stateNames, "hit"));
        Assign(so, "deadState", Match(stateNames, "dead", "die"));

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ranged);

        ApplyPreviewSprite(clone, controller);

        Selection.activeGameObject = clone;
        SceneView.lastActiveSceneView?.FrameSelected();

        Report("EliteEnemy 를 만들었습니다.\n\n" +
               "Animator 상태 연결\n" +
               "  Idle    : " + Read(so, "idleState") + "\n" +
               "  Aim 시작 : " + Read(so, "aimStartState") + "\n" +
               "  조준     : " + Read(so, "aimingState") + "\n" +
               "  발사     : " + Read(so, "fireState") + "\n" +
               "  피격     : " + Read(so, "hitState") + "\n" +
               "  사망     : " + Read(so, "deadState") + "\n\n" +
               "스탯, 감지 범위, 투사체는 기존 적의 설정을 그대로 복사했습니다.");
    }

    static void ApplyPreviewSprite(GameObject target, AnimatorController controller)
    {
        AnimatorState defaultState = controller.layers.Length > 0
            ? controller.layers[0].stateMachine.defaultState
            : null;

        AnimationClip clip = defaultState != null ? defaultState.motion as AnimationClip : null;

        if (clip == null)
            return;

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            ObjectReferenceKeyframe[] keys =
                AnimationUtility.GetObjectReferenceCurve(clip, binding);

            if (keys == null || keys.Length == 0)
                continue;

            Sprite sprite = keys[0].value as Sprite;

            if (sprite == null)
                continue;

            SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();

            if (renderer != null)
                renderer.sprite = sprite;

            return;
        }
    }

    static List<string> CollectStates(AnimatorController controller)
    {
        List<string> names = new List<string>();

        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            foreach (ChildAnimatorState child in layer.stateMachine.states)
                names.Add(child.state.name);
        }

        return names;
    }

    static string Match(List<string> names, params string[] keywords)
    {
        foreach (string name in names)
        {
            string lower = name.ToLowerInvariant();

            foreach (string keyword in keywords)
            {
                if (lower.Contains(keyword))
                    return name;
            }
        }

        return "";
    }

    static string MatchAimStart(List<string> names)
    {
        foreach (string name in names)
        {
            string lower = name.ToLowerInvariant();

            if (lower.Contains("aim") && lower.Contains("start"))
                return name;
        }

        return "";
    }

    static string MatchAiming(List<string> names)
    {
        foreach (string name in names)
        {
            string lower = name.ToLowerInvariant();

            if (lower.Contains("aim") && !lower.Contains("start"))
                return name;
        }

        return "";
    }

    static void Assign(SerializedObject so, string field, string value)
    {
        SerializedProperty property = so.FindProperty(field);

        if (property != null && !string.IsNullOrEmpty(value))
            property.stringValue = value;
    }

    static string Read(SerializedObject so, string field)
    {
        SerializedProperty property = so.FindProperty(field);

        return property != null && !string.IsNullOrEmpty(property.stringValue)
            ? property.stringValue
            : "(찾지 못함)";
    }

    static void Report(string message)
    {
        EditorUtility.DisplayDialog("엘리트몹 설정", message, "확인");
    }
}
#endif
