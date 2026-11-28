
using System;
using System.Collections.Generic;
using UnityEngine;

public enum MathType
{
    Increase,
    Decrease,
    Add,
    Remove
}

public class EntityStat : MonoBehaviour
{
    Dictionary<string, float> baseValue = new();
    Dictionary<string, float> resultValue = new();

    public List<Buf> bufs = new();

    public event Action<string> OnStatChanged;

    public struct Buf
    {
        public string key;
        public MathType mathType;
        public float value;
    }

    [System.Serializable]
    struct StatValue
    {
        public string Key;
        public float Value;
    }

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

    public event Action<int, int> OnHealthChanged;

    void Awake()
    {
        foreach (StatValue val in defaultStat)
            baseValue[val.Key] = val.Value;

        foreach (StatValue val in requiredStat)
        {
            if (!baseValue.ContainsKey(val.Key))
                baseValue[val.Key] = val.Value;
        }

        foreach (string key in new List<string>(baseValue.Keys))
            Calc(key);

        currentHealth = maxHealth;
    }

    public float GetResultValue(string key)
    {
        if (resultValue.TryGetValue(key, out float value))
            return value;

        if (!baseValue.ContainsKey(key))
            baseValue[key] = 0f;

        return Calc(key);
    }

    public float GetBaseValue(string key)
    {
        return baseValue.TryGetValue(key, out float value) ? value : 0f;
    }

    public void SetBaseValue(string key, float value)
    {
        baseValue[key] = value;
        Calc(key);
    }

    public float Calc(string key)
    {
        if (!baseValue.TryGetValue(key, out float value))
            value = baseValue[key] = 0f;

        float increase = 100;

        foreach (Buf buf in bufs)
        {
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

        float result = resultValue[key] = value * increase * 0.01f;

        OnStatChanged?.Invoke(key);

        return result;
    }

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

    public void RemoveBuf(Buf buf)
    {
        if (bufs.Remove(buf))
            Calc(buf.key);
    }

    public void TakeDamage(int damage)
    {
        int previousHealth = currentHealth;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);

        if (previousHealth != currentHealth)
            OnHealthChanged?.Invoke(previousHealth, currentHealth);
    }

    public void Heal(int amount)
    {
        int previousHealth = currentHealth;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);

        if (previousHealth != currentHealth)
            OnHealthChanged?.Invoke(previousHealth, currentHealth);
    }
}
