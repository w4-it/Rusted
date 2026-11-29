
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Daniel
{
    // 플레이어가 끼고 있는 파츠를 관리한다.
    // 파츠를 끼면 그 효과를 EntityStat 에 버프로 넣고, 빼면 넣었던 버프를 그대로 도로 뺀다.
    // 슬롯은 메인 2칸(증기, 전기)과 서브 여러 칸으로 나뉜다.
    [RequireComponent(typeof(EntityStat))]
    public class PlayerParts : MonoBehaviour
    {
        [Header("서브 슬롯")]
        [SerializeField, Min(0)] private int subSlotCount = 2;

        [Tooltip("서브 슬롯이 꽉 찼을 때 가장 먼저 장착한 파츠를 교체한다.\n" +
                 "꺼두면 슬롯이 꽉 찼을 때 획득이 거부된다.")]
        [SerializeField] private bool replaceOldestSub = false;

        [Tooltip("같은 서브 파츠를 두 슬롯에 동시에 끼울 수 있게 한다.")]
        [SerializeField] private bool allowDuplicateSub = true;

        [Header("시작할 때 장착할 파츠 (메인 슬롯은 같은 계열을 먹으면 항상 교체됨)")]
        [SerializeField] private PartData startingMainSteam;
        [SerializeField] private PartData startingMainElectric;
        [SerializeField] private List<PartData> startingSubs = new();

        // 장착 상태가 바뀔 때 알려준다. UI 가 이걸 듣고 갱신한다
        public event Action OnPartsChanged;

        // 파츠가 빠질 때 어떤 파츠였는지 알려준다
        public event Action<PartData> OnPartUnequipped;

        EntityStat stat;

        // 슬롯 한 칸. 끼운 파츠와, 그 파츠 때문에 넣은 버프들을 같이 들고 있는다.
        // 버프를 기억해둬야 뺄 때 정확히 그것만 되돌릴 수 있다
        class Slot
        {
            public PartData data;
            public int order;  // 몇 번째로 끼웠는지. 가장 오래된 것을 찾을 때 쓴다
            public readonly List<EntityStat.Buf> bufs = new();

            public bool IsEmpty
            {
                get { return data == null; }
            }
        }

        Slot mainSteam;
        Slot mainElectric;
        Slot[] subs;

        int orderCounter;

        public int SubSlotCount
        {
            get { return subs != null ? subs.Length : subSlotCount; }
        }

        void Awake()
        {
            stat = GetComponent<EntityStat>();

            mainSteam = new Slot();
            mainElectric = new Slot();

            subs = new Slot[Mathf.Max(0, subSlotCount)];

            for (int i = 0; i < subs.Length; i++)
                subs[i] = new Slot();
        }

        // 인스펙터에 넣어둔 시작 파츠를 끼운다
        void Start()
        {
            if (startingMainSteam != null)
                Equip(startingMainSteam);

            if (startingMainElectric != null)
                Equip(startingMainElectric);

            foreach (PartData part in startingSubs)
                Equip(part);
        }

        public PartData GetMain(PartType type)
        {
            Slot slot = MainSlot(type);

            return slot != null ? slot.data : null;
        }

        public PartData GetSub(int index)
        {
            if (subs == null || index < 0 || index >= subs.Length)
                return null;

            return subs[index].data;
        }

        // 이 파츠를 이미 끼고 있는지 확인한다
        public bool IsEquipped(PartData data)
        {
            if (data == null)
                return false;

            if (mainSteam.data == data || mainElectric.data == data)
                return true;

            foreach (Slot slot in subs)
            {
                if (slot.data == data)
                    return true;
            }

            return false;
        }

        public int EquippedSubCount()
        {
            int count = 0;

            foreach (Slot slot in subs)
            {
                if (!slot.IsEmpty)
                    count++;
            }

            return count;
        }

        public bool HasFreeSubSlot()
        {
            return FindEmptySubIndex() >= 0;
        }

        // 파츠를 끼운다. 성공하면 true. PartPickup 이 이 결과를 보고 아이템을 없앨지 정한다
        public bool Equip(PartData data)
        {
            if (data == null)
                return false;

            if (data.category == PartCategory.Main)
                return EquipMain(data);

            if (!allowDuplicateSub && IsEquipped(data))
                return false;

            return EquipSub(data);
        }

        // 메인은 계열마다 한 칸이라, 같은 계열을 끼우면 원래 있던 것이 빠진다
        bool EquipMain(PartData data)
        {
            Slot slot = MainSlot(data.partType);

            if (slot == null)
                return false;

            // 이미 같은 것을 끼고 있으면 아무것도 하지 않는다
            if (slot.data == data)
                return false;

            Clear(slot);
            Fill(slot, data);

            OnPartsChanged?.Invoke();

            return true;
        }

        bool EquipSub(PartData data)
        {
            if (subs == null || subs.Length == 0)
                return false;

            int index = FindEmptySubIndex();

            // 빈 칸이 없으면 설정에 따라 가장 오래된 것을 밀어내거나 거부한다
            if (index < 0)
            {
                if (!replaceOldestSub)
                    return false;

                index = FindOldestSubIndex();
            }

            return EquipSubAt(data, index);
        }

        // 특정 서브 칸에 직접 끼운다
        public bool EquipSubAt(PartData data, int index)
        {
            if (data == null || subs == null)
                return false;

            if (index < 0 || index >= subs.Length)
                return false;

            Clear(subs[index]);
            Fill(subs[index], data);

            OnPartsChanged?.Invoke();

            return true;
        }

        public bool UnequipMain(PartType type)
        {
            Slot slot = MainSlot(type);

            if (slot == null || slot.IsEmpty)
                return false;

            Clear(slot);
            OnPartsChanged?.Invoke();

            return true;
        }

        public bool UnequipSub(int index)
        {
            if (subs == null || index < 0 || index >= subs.Length)
                return false;

            if (subs[index].IsEmpty)
                return false;

            Clear(subs[index]);
            OnPartsChanged?.Invoke();

            return true;
        }

        // 어느 칸에 있든 이 파츠를 찾아서 뺀다
        public bool Unequip(PartData data)
        {
            if (data == null)
                return false;

            if (mainSteam.data == data)
                return UnequipMain(PartType.Steam);

            if (mainElectric.data == data)
                return UnequipMain(PartType.Electric);

            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i].data == data)
                    return UnequipSub(i);
            }

            return false;
        }

        public void UnequipAll()
        {
            Clear(mainSteam);
            Clear(mainElectric);

            foreach (Slot slot in subs)
                Clear(slot);

            OnPartsChanged?.Invoke();
        }

        Slot MainSlot(PartType type)
        {
            return type == PartType.Steam ? mainSteam : mainElectric;
        }

        // 비어 있는 서브 칸의 번호를 찾는다. 없으면 -1
        int FindEmptySubIndex()
        {
            if (subs == null)
                return -1;

            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i].IsEmpty)
                    return i;
            }

            return -1;
        }

        // 가장 먼저 끼웠던 서브 칸을 찾는다. order 가 작을수록 오래된 것이다
        int FindOldestSubIndex()
        {
            int index = 0;
            int oldest = int.MaxValue;

            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i].IsEmpty)
                    continue;

                if (subs[i].order < oldest)
                {
                    oldest = subs[i].order;
                    index = i;
                }
            }

            return index;
        }

        // 슬롯에 파츠를 넣고 그 효과를 스탯에 반영한다
        void Fill(Slot slot, PartData data)
        {
            if (stat == null)
                stat = GetComponent<EntityStat>();

            slot.data = data;
            slot.order = ++orderCounter;

            // 넣은 버프를 슬롯에 기억해둬야 나중에 정확히 그것만 뺄 수 있다
            foreach (PartData.StatBonus bonus in data.BuildBonuses())
            {
                EntityStat.Buf buf = stat.AddBuf(
                    bonus.key,
                    bonus.mathType,
                    bonus.value
                );

                slot.bufs.Add(buf);
            }
        }

        // 슬롯을 비우고 그 파츠가 넣었던 버프를 전부 되돌린다
        void Clear(Slot slot)
        {
            if (slot.IsEmpty)
                return;

            foreach (EntityStat.Buf buf in slot.bufs)
                stat.RemoveBuf(buf);

            slot.bufs.Clear();

            PartData removed = slot.data;
            slot.data = null;

            OnPartUnequipped?.Invoke(removed);
        }
    }
}
