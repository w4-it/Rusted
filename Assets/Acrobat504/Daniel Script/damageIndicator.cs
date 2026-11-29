using System;
using UnityEngine;
using UnityEngine.UI;

// 피해를 입었을 때 숫자가 위로 떠오르는 데미지 표시 컴포넌트.
// 프리팹 하나를 원본으로 두고, IndicateDamage를 호출할 때마다 복제본을 하나씩 찍어낸다.
public class damageIndicator : MonoBehaviour
{
    // 데미지 숫자가 표시될 텍스트
    [SerializeField] Text text;

    // time = 생성 후 흐른 시간, floatingScale = 위로 떠오르는 속도
    [SerializeField] float time, floatingScale;

    // 어디서든 꺼내 쓸 수 있도록 참조를 들고 있는 정적 변수
    public static damageIndicator Instance = null;

    void Start()
    {
        Instance = this;
    }

    void Update()
    {
        time += Time.deltaTime;

        // 매 프레임 조금씩 위로 올라간다
        transform.Translate(Vector2.up * floatingScale * Time.deltaTime);

        // 2초가 지나면 스스로 제거한다
        if (time > 2f)
        {
            Destroy(gameObject);
        }
    }

    // 지정한 위치에 데미지 숫자를 띄운다.
    // 자기 자신을 복제하는 방식이라, 이 컴포넌트가 붙은 원본은 씬에 남아 있어야 한다.
    public void IndicateDamage(float damage, Vector2 pos, Color color)
    {
        damageIndicator indicator = Instantiate(this, pos, Quaternion.identity);

        // 소수점은 버리고 정수로 표시한다
        indicator.text.text = Mathf.Round(damage).ToString();
        indicator.text.color = color;
    }
}
