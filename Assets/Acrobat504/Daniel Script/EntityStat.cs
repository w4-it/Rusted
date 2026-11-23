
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
        {
            baseValue[val.Key] = val.Value;
            Calc(val.Key);
        }

        currentHealth = maxHealth;
    }

    public float GetResultValue(string key)
    {
        return resultValue[key];
    }

    public float GetBaseValue(string key)
    {
        return baseValue[key];
    }

    public float Calc(string key)
    {
        float value = baseValue[key];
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

        return resultValue[key] = value * increase * 0.01f;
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
