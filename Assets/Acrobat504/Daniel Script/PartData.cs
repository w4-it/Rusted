
using System.Collections.Generic;
using UnityEngine;

namespace Daniel
{
    // 파츠의 계열. 메인 슬롯은 계열마다 한 칸씩이다
    public enum PartType
    {
        Steam,
        Electric
    }

    // 파츠가 들어갈 슬롯의 종류
    public enum PartCategory
    {
        Main,
        Sub
    }

    // 파츠 하나의 정보를 담는 에셋.
    // ScriptableObject 라서 씬에 놓지 않고 파일로만 존재하며, 여러 곳에서 같은 파일을 가리켜 쓴다.
    // Project 창 우클릭 > Create > Daniel > Part Data 로 만든다.
    [CreateAssetMenu(fileName = "Part_", menuName = "Daniel/Part Data")]
    public class PartData : ScriptableObject
    {
        // 스탯 하나를 얼마나 올릴지 적어두는 묶음
        [System.Serializable]
        public struct StatBonus
        {
            [Tooltip("EntityStat 의 스탯 키\n" +
                     "attackDamage / defense / increaseDamage / critPer / critMul / " +
                     "hurtDamage / atkSpeed / moveSpeed / gaugeSegment")]
            public string key;

            [Tooltip("Add = 고정값 더하기, Increase = 퍼센트 증가")]
            public MathType mathType;

            public float value;
        }

        [Header("정보")]
        public string partName = "새 파츠";

        [TextArea(2, 4)]
        public string description;

        public Sprite icon;

        [Tooltip("Main = 증기/전기 메인 슬롯에 1개씩, Sub = 서브 슬롯에 2개까지")]
        public PartCategory category = PartCategory.Main;

        [Tooltip("메인 파츠일 때 어느 메인 슬롯에 들어갈지 결정한다.\n" +
                 "서브 파츠에서는 표시용으로만 쓰인다.")]
        public PartType partType = PartType.Steam;

        [Header("증기 계열 효과")]
        [Tooltip("이동 속도 증가량 (고정값)")]
        public float moveSpeed = 0f;

        [Tooltip("행동 게이지 칸 수 증가량 (대시 / 2단 점프 / 공중부양에 쓰이는 칸)")]
        public int gaugeSegment = 0;

        [Header("전기 계열 효과")]
        [Tooltip("공격력 증가량 (고정값)")]
        public float attackDamage = 0f;

        [Tooltip("공격력 증가율 (%)")]
        public float attackDamagePercent = 0f;

        [Tooltip("공격 속도 증가량 (공격 쿨타임이 그만큼 빨리 줄어든다)")]
        public float atkSpeed = 0f;

        [Header("추가 효과 (선택)")]
        [Tooltip("위에 없는 스탯을 직접 올리고 싶을 때 사용")]
        public List<StatBonus> extraBonuses = new();

        // 위에 적어둔 값들을 실제로 적용할 버프 목록으로 바꿔준다.
        // PlayerParts 가 장착할 때 이걸 받아서 EntityStat 에 넣는다
        public List<StatBonus> BuildBonuses()
        {
            List<StatBonus> list = new List<StatBonus>();

            AddIfNotZero(list, "moveSpeed", MathType.Add, moveSpeed);
            AddIfNotZero(list, "gaugeSegment", MathType.Add, gaugeSegment);
            AddIfNotZero(list, "attackDamage", MathType.Add, attackDamage);
            AddIfNotZero(list, "attackDamage", MathType.Increase, attackDamagePercent);
            AddIfNotZero(list, "atkSpeed", MathType.Add, atkSpeed);

            foreach (StatBonus extra in extraBonuses)
            {
                // 키를 비워둔 줄은 건너뛴다
                if (string.IsNullOrWhiteSpace(extra.key))
                    continue;

                AddIfNotZero(list, extra.key, extra.mathType, extra.value);
            }

            return list;
        }

        // 0인 값은 넣어봤자 아무 효과도 없으므로 목록에서 빼둔다
        static void AddIfNotZero(List<StatBonus> list, string key, MathType mathType, float value)
        {
            if (Mathf.Approximately(value, 0f))
                return;

            list.Add(new StatBonus
            {
                key = key,
                mathType = mathType,
                value = value
            });
        }

        // 아래 셋은 인스펙터 제목줄을 우클릭하면 나오는 메뉴다.
        // 빈 파츠를 처음부터 채우기 번거로울 때 기본값을 한 번에 넣어준다

        [ContextMenu("증기 메인 파츠 기본값 넣기")]
        void FillSteamDefaults()
        {
            category = PartCategory.Main;
            partType = PartType.Steam;
            moveSpeed = 1f;
            gaugeSegment = 1;
            attackDamage = 0f;
            attackDamagePercent = 0f;
            atkSpeed = 0f;
        }

        [ContextMenu("전기 메인 파츠 기본값 넣기")]
        void FillElectricDefaults()
        {
            category = PartCategory.Main;
            partType = PartType.Electric;
            moveSpeed = 0f;
            gaugeSegment = 0;
            attackDamage = 2f;
            attackDamagePercent = 0f;
            atkSpeed = 20f;
        }

        [ContextMenu("서브 파츠 기본값 넣기")]
        void FillSubDefaults()
        {
            category = PartCategory.Sub;
            moveSpeed = 0f;
            gaugeSegment = 0;
            attackDamage = 1f;
            attackDamagePercent = 0f;
            atkSpeed = 0f;
        }
    }
}
