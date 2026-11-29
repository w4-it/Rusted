#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 대시가 벽과 바닥을 통과하는 문제를 잡아주는 에디터 도구.
// 나중에 추가한 필드들이라 이미 씬에 놓여 있던 플레이어에는 0이 들어가 있다.
// 0이 들어간 칸만 골라서 제대로 된 값으로 채운다.
public static class DashCollisionSetup
{
    // 지형 검사에 쓰는 원 반지름
    const float CastRadius = 0.3f;

    // 순간이동을 나눠서 진행하는 간격
    const float StepSize = 0.5f;

    [MenuItem("Tools/Rusted/대시 지형 충돌 보정")]
    public static void Run()
    {
        List<string> log = new List<string>();

        PlayerBattle player = Object.FindFirstObjectByType<PlayerBattle>();

        if (player == null)
        {
            EditorUtility.DisplayDialog(
                "대시 지형 충돌 보정",
                "씬에서 PlayerBattle 을 찾지 못했습니다.",
                "확인"
            );

            return;
        }

        SerializedObject so = new SerializedObject(player);

        SerializedProperty mask = so.FindProperty("dashBlockMask");
        SerializedProperty radius = so.FindProperty("dashCastRadius");
        SerializedProperty step = so.FindProperty("dashStepSize");

        // 대시가 막혀야 할 레이어는 바닥 판정과 같은 것을 쓴다
        if (mask != null && mask.intValue == 0)
        {
            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            if (movement == null)
            {
                log.Add("PlayerMovement 가 없어 레이어를 가져오지 못했습니다.");
            }
            else if (movement.GroundMask.value == 0)
            {
                log.Add("PlayerMovement 의 Ground Mask 도 비어 있습니다. 먼저 바닥 레이어를 지정하세요.");
            }
            else
            {
                mask.intValue = movement.GroundMask.value;
                log.Add("Dash Block Mask 를 바닥 레이어와 같게 맞췄습니다.");
            }
        }

        if (radius != null && radius.floatValue <= 0f)
        {
            radius.floatValue = CastRadius;
            log.Add("Dash Cast Radius 를 " + CastRadius + " 로 맞췄습니다.");
        }

        if (step != null && step.floatValue <= 0f)
        {
            step.floatValue = StepSize;
            log.Add("Dash Step Size 를 " + StepSize + " 로 맞췄습니다.");
        }

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(player);

        EditorUtility.DisplayDialog(
            "대시 지형 충돌 보정",
            log.Count > 0 ? string.Join("\n", log) : "이미 전부 설정되어 있습니다.",
            "확인"
        );
    }
}
#endif
