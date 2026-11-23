
using System;
using System.Collections.Generic;
using UnityEngine;

public class EntityHealth : MonoBehaviour
{
    EntityStat stat;

    public float health;
    public float maxHealth;
    public bool isDeath;

    public class Context
    {
        public float damage;
        public EntityHealth attacker;
        public bool canceled;
    }

    List<Action<Context>> onDamageEv = new();
    List<Action<Context>> onGiveDamageEv = new();
    List<Action<Context>> onDeathEv = new();

    public event Action<float, float> OnHealthChanged;

    void Awake()
    {
        stat = GetComponent<EntityStat>();
        ResetHealth();
    }

    public void ResetHealth()
    {
        health = maxHealth;
        isDeath = false;

        OnHealthChanged?.Invoke(health, maxHealth);
    }

    public void OnDamage(Action<Context> action)
    {
        onDamageEv.Add(action);
    }

    public void OnGiveDamage(Action<Context> action)
    {
        onGiveDamageEv.Add(action);
    }

    public void OnDeath(Action<Context> action)
    {
        onDeathEv.Add(action);
    }

    public void GetDamage(float damage, EntityHealth attacker = null)
    {
        if (isDeath)
            return;

        Context ctx = new Context
        {
            damage = damage,
            attacker = attacker
        };

        float critPer = 0;
        float critMul = 0;

        foreach (var c in onDamageEv)
            c.Invoke(ctx);

        if (attacker != null)
        {
            critPer = attacker.stat.GetResultValue("critPer");
            critMul = attacker.stat.GetResultValue("critMul");

            foreach (var c in attacker.onGiveDamageEv)
                c.Invoke(ctx);
        }

        if (ctx.canceled)
            return;

        float dmg = ctx.damage;

        dmg *= 1 + stat.GetResultValue("increaseDamage") / 100;

        if (UnityEngine.Random.Range(0, 100) < critPer)
            dmg *= 1 + critMul / 100;

        dmg -= stat.GetResultValue("defense");

        dmg = Mathf.Max(0, dmg);

        health = Mathf.Max(0, health - dmg);

        OnHealthChanged?.Invoke(health, maxHealth);

        if (health <= 0)
        {
            isDeath = true;

            foreach (var c in onDeathEv)
                c.Invoke(ctx);
        }
    }

    public void Heal(float amount)
    {
        if (isDeath)
            return;

        health = Mathf.Clamp(health + amount, 0, maxHealth);

        OnHealthChanged?.Invoke(health, maxHealth);
    }
}
