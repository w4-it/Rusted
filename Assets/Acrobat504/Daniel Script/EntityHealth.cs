using System;
using System.Collections.Generic;
using UnityEngine;

public class EntityHealth : MonoBehaviour
{
    EntityStat stat;

    public bool isDeath;

    public struct Context
    {
        public float damage;
        public EntityHealth attacker;
        public bool canceled;
    }

    List<Action<Context>> onDamageEv = new();
    List<Action<Context>> onGiveDamageEv = new();
    List<Action<Context>> onDeathEv = new();

    void Awake()
    {
        stat = GetComponent<EntityStat>();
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
        if (isDeath || stat == null)
            return;

        Context ctx = new Context
        {
            damage = damage,
            attacker = attacker,
            canceled = false
        };

        foreach (var c in onDamageEv)
            c.Invoke(ctx);

        if (ctx.canceled)
            return;

        float dmg = ctx.damage;

        if (attacker != null && attacker.stat != null)
        {
            float critPer = attacker.stat.GetResultValue("critPer");
            float critMul = attacker.stat.GetResultValue("critMul");

            foreach (var c in attacker.onGiveDamageEv)
                c.Invoke(ctx);

            if (UnityEngine.Random.Range(0, 100) < critPer)
                dmg *= 1 + critMul / 100f;
        }

        dmg *= 1 + stat.GetResultValue("increaseDamage") / 100f;
        dmg -= stat.GetResultValue("defense");

        dmg = Mathf.Max(0, dmg);

        stat.TakeDamage(Mathf.CeilToInt(dmg));

        Debug.Log(gameObject.name + " 피해: " + dmg + " / 남은 체력: " + stat.currentHealth);

        if (stat.currentHealth <= 0)
        {
            isDeath = true;

            foreach (var c in onDeathEv)
                c.Invoke(ctx);
        }
    }
}
