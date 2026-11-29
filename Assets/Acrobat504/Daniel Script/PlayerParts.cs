
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Daniel
{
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

        public event Action OnPartsChanged;

        public event Action<PartData> OnPartUnequipped;

        EntityStat stat;

        class Slot
        {
            public PartData data;
            public int order;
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

        bool EquipMain(PartData data)
        {
            Slot slot = MainSlot(data.partType);

            if (slot == null)
                return false;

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

            if (index < 0)
            {
                if (!replaceOldestSub)
                    return false;

                index = FindOldestSubIndex();
            }

            return EquipSubAt(data, index);
        }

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

        void Fill(Slot slot, PartData data)
        {
            if (stat == null)
                stat = GetComponent<EntityStat>();

            slot.data = data;
            slot.order = ++orderCounter;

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
