using System;
using System.Collections.Generic;
using UnityEngine;

// 플레이어와 적이 공통으로 쓰는 피해 처리 창구.
// 실제 체력 숫자는 EntityStat이 들고 있고, 이 컴포넌트는 "맞았을 때 무슨 일이 일어나는가"를 담당한다.
// 피격/가해/사망 시점에 다른 컴포넌트들이 끼어들 수 있도록 이벤트를 열어둔다.
public class EntityHealth : MonoBehaviour
{
    EntityStat stat;

    // 이미 죽었는지 여부. 죽은 대상이 또 맞는 것을 막는다
    public bool isDeath;

    // 피격 한 번에 대한 정보 묶음.
    // class인 점이 중요하다. 이벤트를 받은 쪽에서 canceled를 true로 바꾸면 그 변경이 여기까지 전달된다.
    // struct로 두면 복사본이 전달되어 취소가 먹히지 않는다(대시 무적이 작동하지 않던 원인이었다).
    public class Context
    {
        public float damage;           // 들어온 피해량
        public EntityHealth attacker;  // 때린 쪽. 없을 수도 있다
        public bool canceled;          // true로 바꾸면 이번 피격을 무효로 돌린다
        public Vector2 hitDirection;   // 밀려날 방향. 넉백 계산에 쓴다
    }

    // 이벤트를 받을 함수들의 목록
    List<Action<Context>> onDamageEv = new();      // 내가 맞았을 때
    List<Action<Context>> onGiveDamageEv = new();  // 내가 때렸을 때
    List<Action<Context>> onDeathEv = new();       // 내가 죽었을 때

    public void HealFull()
    {
        if (stat == null || isDeath)
            return;

        stat.HealFull();
    }

    void Awake()
    {
        stat = GetComponent<EntityStat>();
    }

    // 피격 시 호출받을 함수를 등록한다
    public void OnDamage(Action<Context> action)
    {
        onDamageEv.Add(action);
    }

    // 가해 시 호출받을 함수를 등록한다
    public void OnGiveDamage(Action<Context> action)
    {
        onGiveDamageEv.Add(action);
    }

    // 사망 시 호출받을 함수를 등록한다
    public void OnDeath(Action<Context> action)
    {
        onDeathEv.Add(action);
    }

    // 방향 정보 없이 피해를 준다. 기존 호출부 호환을 위해 남겨둔 형태
    public void GetDamage(float damage, EntityHealth attacker = null)
    {
        GetDamage(damage, attacker, Vector2.zero);
    }

    // 피해 처리의 본체
    public void GetDamage(float damage, EntityHealth attacker, Vector2 hitDirection)
    {
        // 이미 죽었거나 스탯이 없으면 아무것도 하지 않는다
        if (isDeath || stat == null)
            return;

        // 방향을 따로 받지 않았으면 때린 쪽에서 나를 향하는 방향으로 자동 계산한다
        if (hitDirection == Vector2.zero && attacker != null)
            hitDirection = transform.position - attacker.transform.position;

        Context ctx = new Context
        {
            damage = damage,
            attacker = attacker,
            canceled = false,

            // 길이를 1로 맞춰둔다. 너무 짧으면 방향이 없는 것으로 친다
            hitDirection = hitDirection.sqrMagnitude > 0.0001f
                ? hitDirection.normalized
                : Vector2.zero
        };

        // 등록된 피격 반응들을 먼저 실행한다. 여기서 무적 판정 등이 걸릴 수 있다
        foreach (var c in onDamageEv)
            c.Invoke(ctx);

        // 누군가 취소했으면 체력을 깎지 않고 끝낸다
        if (ctx.canceled)
            return;

        float dmg = ctx.damage;

        // 공격자가 있으면 공격자 쪽 보정(치명타 등)을 적용한다
        if (attacker != null && attacker.stat != null)
        {
            float critPer = attacker.stat.GetResultValue("critPer");  // 치명타 확률(%)
            float critMul = attacker.stat.GetResultValue("critMul");  // 치명타 추가 피해(%)

            foreach (var c in attacker.onGiveDamageEv)
                c.Invoke(ctx);

            if (UnityEngine.Random.Range(0, 100) < critPer)
                dmg *= 1 + critMul / 100f;
        }

        // 받는 쪽 보정. 받는 피해 증가율을 곱하고 방어력을 뺀다
        dmg *= 1 + stat.GetResultValue("increaseDamage") / 100f;
        dmg -= stat.GetResultValue("defense");

        // 방어력이 높아도 회복되지는 않도록 0 밑으로는 내려가지 않게 한다
        dmg = Mathf.Max(0, dmg);

        // 올림 처리해서 체력에 반영한다. 0.1이라도 들어오면 최소 1은 깎인다
        stat.TakeDamage(Mathf.CeilToInt(dmg));

        Debug.Log(gameObject.name + " 피해: " + dmg + " / 남은 체력: " + stat.currentHealth);

        // 체력이 바닥나면 사망 처리
        if (stat.currentHealth <= 0)
        {
            isDeath = true;

            foreach (var c in onDeathEv)
                c.Invoke(ctx);
        }
    }
}
