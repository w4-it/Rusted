
using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

public class EntityHealth : MonoBehaviour
{
    EntityStat stat;

    public bool isDeath;

    [Header("Camera Shake")]
    [SerializeField] CinemachineImpulseSource impulseSource;

    [SerializeField] float damageShakeMultiplier = 0.08f;
    [SerializeField] float minShakeStrength = 0.15f;
    [SerializeField] float maxShakeStrength = 1.2f;

    public class Context
    {
        public float damage;
        public EntityHealth attacker;
        public bool canceled;
        public Vector2 hitDirection;
    }

    List<Action<Context>> onDamageEv = new();
    List<Action<Context>> onGiveDamageEv = new();
    List<Action<Context>> onDeathEv = new();

    void Awake()
    {
        stat = GetComponent<EntityStat>();

        if (impulseSource == null)
            impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    public void HealFull()
    {
        if (stat == null || isDeath)
            return;

        stat.HealFull();
    }

    // 부활
    public void Revive()
    {
        if (stat == null)
            return;

        isDeath = false;
        stat.HealFull();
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

    // 일반 피해
    public void GetDamage(float damage, EntityHealth attacker = null)
    {
        GetDamage(damage, attacker, Vector2.zero);
    }

    public void GetDamage(
        float damage,
        EntityHealth attacker,
        Vector2 hitDirection
    )
    {
        if (isDeath || stat == null)
            return;

        if (hitDirection == Vector2.zero && attacker != null)
        {
            hitDirection =
                transform.position - attacker.transform.position;
        }

        Context ctx = new Context
        {
            damage = damage,
            attacker = attacker,
            canceled = false,
            hitDirection = hitDirection.sqrMagnitude > 0.0001f
                ? hitDirection.normalized
                : Vector2.zero
        };

        foreach (var c in onDamageEv)
            c.Invoke(ctx);

        if (ctx.canceled)
            return;

        float dmg = ctx.damage;

        if (attacker != null && attacker.stat != null)
        {
            float critPer =
                attacker.stat.GetResultValue("critPer");

            float critMul =
                attacker.stat.GetResultValue("critMul");

            foreach (var c in attacker.onGiveDamageEv)
                c.Invoke(ctx);

            if (UnityEngine.Random.Range(0, 100) < critPer)
                dmg *= 1 + critMul / 100f;
        }

        dmg *= 1 +
            stat.GetResultValue("increaseDamage") / 100f;

        dmg -= stat.GetResultValue("defense");

        dmg = Mathf.Max(0, dmg);

        ApplyDamage(dmg, ctx);
    }

    // 즉사: 무적 판정을 무시한다.
    public void InstantKill()
    {
        if (isDeath || stat == null)
            return;

        Context ctx = new Context
        {
            damage = stat.currentHealth,
            attacker = null,
            canceled = false,
            hitDirection = Vector2.zero
        };

        ApplyDamage(stat.currentHealth, ctx);
    }

    // 실제 체력 감소 및 사망 처리
    void ApplyDamage(float damage, Context ctx)
    {
        float previousHealth = stat.currentHealth;

        stat.TakeDamage(Mathf.CeilToInt(damage));

        float actualDamage =
            previousHealth - stat.currentHealth;

        Debug.Log(
            gameObject.name +
            " 피해: " + actualDamage +
            " / 남은 체력: " + stat.currentHealth
        );

        if (actualDamage > 0)
            ShakeCamera(actualDamage);

        if (stat.currentHealth <= 0)
        {
            isDeath = true;

            foreach (var c in onDeathEv)
                c.Invoke(ctx);
        }
    }

    // 피해량에 따른 카메라 흔들림
    void ShakeCamera(float damage)
    {
        if (impulseSource == null)
            return;

        float strength = Mathf.Clamp(
            damage * damageShakeMultiplier,
            minShakeStrength,
            maxShakeStrength
        );

        impulseSource.GenerateImpulse(
            Vector3.right * strength
        );
    }
}
