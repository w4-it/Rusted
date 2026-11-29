
using System;
using System.Collections.Generic;
using UnityEngine;

// 버프가 스탯을 바꾸는 방식
public enum MathType
{
    Increase,  // 비율 증가 (%)
    Decrease,  // 비율 감소 (%)
    Add,       // 고정값 증가
    Remove     // 고정값 감소
}

// 플레이어와 적이 공통으로 쓰는 스탯 보관소.
// 스탯을 변수가 아니라 문자열 키로 관리해서, 새 스탯을 추가할 때 코드를 고칠 필요가 없게 했다.
// 파츠 장착 같은 임시 효과는 버프 목록에 넣었다 빼는 식으로 처리한다.
public class EntityStat : MonoBehaviour
{
    // 버프가 붙기 전의 기본값
    Dictionary<string, float> baseValue = new();

    // 버프까지 전부 계산한 최종값. 캐시 역할을 한다
    Dictionary<string, float> resultValue = new();

    // 현재 걸려 있는 버프 목록
    public List<Buf> bufs = new();

    // 스탯이 바뀔 때 알려준다. 인자는 바뀐 스탯의 키
    public event Action<string> OnStatChanged;

    // 버프 하나의 정보
    public struct Buf
    {
        public string key;        // 어떤 스탯에 걸리는지
        public MathType mathType; // 어떤 방식으로 적용할지
        public float value;       // 수치
    }

    // 인스펙터에서 스탯을 키-값 쌍으로 편집하기 위한 구조체
    [System.Serializable]
    struct StatValue
    {
        public string Key;
        public float Value;
    }

    // 인스펙터에서 조정할 수 있는 시작 스탯
    [SerializeField]
    List<StatValue> defaultStat = new()
    {
        new StatValue { Key = "attackDamage", Value = 5 },
        new StatValue { Key = "defense", Value = 0 },
        new StatValue { Key = "increaseDamage", Value = 0 },
        new StatValue { Key = "critPer", Value = 3 },
        new StatValue { Key = "critMul", Value = 0 },
        new StatValue { Key = "hurtDamage", Value = 0 },
        new StatValue { Key = "atkSpeed", Value = 0 },
        new StatValue { Key = "moveSpeed", Value = 0 },
        new StatValue { Key = "gaugeSegment", Value = 2 },
    };

    // 반드시 존재해야 하는 스탯 목록.
    // 인스펙터에서 실수로 지워도 Awake에서 이 값으로 다시 채워 넣어 빠진 키가 없게 만든다
    static readonly StatValue[] requiredStat =
    {
        new StatValue { Key = "attackDamage", Value = 5 },
        new StatValue { Key = "defense", Value = 0 },
        new StatValue { Key = "increaseDamage", Value = 0 },
        new StatValue { Key = "critPer", Value = 3 },
        new StatValue { Key = "critMul", Value = 0 },
        new StatValue { Key = "hurtDamage", Value = 0 },
        new StatValue { Key = "atkSpeed", Value = 0 },
        new StatValue { Key = "moveSpeed", Value = 0 },
        new StatValue { Key = "gaugeSegment", Value = 2 },
    };

    public float attackDamage, defense, increaseDamage;
    public float critPer, critMul, hurtDamage, atkSpeed, moveSpeed;

    [Header("Health")]
    public int maxHealth = 10;
    public int currentHealth;

    // 체력이 바뀔 때 알려준다. 인자는 (이전 체력, 새 체력)
    public event Action<int, int> OnHealthChanged;

    void Awake()
    {
        // 인스펙터에 적어둔 값을 먼저 담는다
        foreach (StatValue val in defaultStat)
            baseValue[val.Key] = val.Value;

        // 빠진 필수 스탯이 있으면 기본값으로 채운다
        foreach (StatValue val in requiredStat)
        {
            if (!baseValue.ContainsKey(val.Key))
                baseValue[val.Key] = val.Value;
        }

        // 모든 스탯의 최종값을 한 번 계산해둔다
        foreach (string key in new List<string>(baseValue.Keys))
            Calc(key);

        currentHealth = maxHealth;
    }

    // 버프까지 적용된 최종 스탯값을 가져온다. 실제 게임 로직은 전부 이 값을 쓴다
    public float GetResultValue(string key)
    {
        if (resultValue.TryGetValue(key, out float value))
            return value;

        // 처음 보는 키면 0으로 만들어두고 계산한다. 오타를 내도 에러 없이 0이 나온다
        if (!baseValue.ContainsKey(key))
            baseValue[key] = 0f;

        return Calc(key);
    }

    // 버프를 빼고 기본값만 가져온다
    public float GetBaseValue(string key)
    {
        return baseValue.TryGetValue(key, out float value) ? value : 0f;
    }

    // 기본값을 바꾸고 최종값을 다시 계산한다
    public void SetBaseValue(string key, float value)
    {
        baseValue[key] = value;
        Calc(key);
    }

    // 기본값에 버프를 전부 적용해 최종값을 구한다
    public float Calc(string key)
    {
        if (!baseValue.TryGetValue(key, out float value))
            value = baseValue[key] = 0f;

        // 비율 배율. 100이 기본(변화 없음)이고 여기에 증감이 쌓인다
        float increase = 100;

        foreach (Buf buf in bufs)
        {
            // 다른 스탯의 버프는 건너뛴다
            if (buf.key != key)
                continue;

            switch (buf.mathType)
            {
                case MathType.Increase:
                    increase += buf.value;
                    break;

                case MathType.Decrease:
                    increase -= buf.value;
                    break;

                case MathType.Add:
                    value += buf.value;
                    break;

                case MathType.Remove:
                    value -= buf.value;
                    break;
            }
        }

        // 고정값을 먼저 더한 뒤 비율을 곱한다. 0.01을 곱해 100 기준을 1배로 되돌린다
        float result = resultValue[key] = value * increase * 0.01f;

        OnStatChanged?.Invoke(key);

        return result;
    }

    // 버프를 추가한다. 나중에 제거할 수 있도록 만들어진 버프를 돌려준다
    public Buf AddBuf(string key, MathType mathType, float value)
    {
        Buf buf = new Buf
        {
            key = key,
            mathType = mathType,
            value = value
        };

        bufs.Add(buf);
        Calc(key);

        return buf;
    }

    // AddBuf가 돌려준 버프를 넘기면 그 효과를 제거한다
    public void RemoveBuf(Buf buf)
    {
        if (bufs.Remove(buf))
            Calc(buf.key);
    }

    // 체력을 깎는다. 0 밑으로도, 최대치 위로도 가지 않는다
    public void TakeDamage(int damage)
    {
        int previousHealth = currentHealth;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);

        // 실제로 값이 바뀌었을 때만 알린다. 0에서 또 맞아도 UI가 반응하지 않게 한다
        if (previousHealth != currentHealth)
            OnHealthChanged?.Invoke(previousHealth, currentHealth);
    }

    // 체력을 회복한다
    public void Heal(int amount)
    {
        int previousHealth = currentHealth;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);

        if (previousHealth != currentHealth)
            OnHealthChanged?.Invoke(previousHealth, currentHealth);
    }

    // 체력을 최대로 회복한다
    public void HealFull()
    {
        int previousHealth = currentHealth;

        currentHealth = maxHealth;

        if (previousHealth != currentHealth)
            OnHealthChanged?.Invoke(previousHealth, currentHealth);
    }
}
