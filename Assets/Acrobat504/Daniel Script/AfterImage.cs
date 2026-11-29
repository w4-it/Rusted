using UnityEngine;

// 대시할 때 뒤에 남는 잔상 하나를 담당하는 컴포넌트.
// PlayerBattle이 대시 중에 이 오브젝트를 계속 생성하고, 각 잔상은 스스로 서서히 투명해지다가 사라진다.
public class AfterImage : MonoBehaviour
{
    SpriteRenderer sr;    // 잔상을 그릴 렌더러. Init에서 직접 추가한다
    Color startColor;     // 생성 직후의 색. 여기서부터 알파가 0까지 떨어진다
    float fadeTime;       // 완전히 사라지기까지 걸리는 시간(초)
    float timer;          // 생성 후 흐른 시간

    // 원본 스프라이트를 복사해서 잔상을 만든다.
    // source = 복사할 대상(플레이어의 SpriteRenderer), color = 잔상 색, fade = 사라지는 데 걸리는 시간
    public void Init(SpriteRenderer source, Color color, float fade)
    {
        sr = gameObject.AddComponent<SpriteRenderer>();

        // 원본의 현재 모습을 그대로 베껴온다
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.sortingLayerID = source.sortingLayerID;

        // 잔상은 본체보다 한 단계 뒤에 그려야 본체를 가리지 않는다
        sr.sortingOrder = source.sortingOrder - 1;
        sr.material = source.sharedMaterial;

        // 위치와 방향도 생성 시점의 원본과 똑같이 맞춘다
        transform.position = source.transform.position;
        transform.rotation = source.transform.rotation;
        transform.localScale = source.transform.lossyScale;

        startColor = color;
        fadeTime = fade;
        sr.color = startColor;
    }

    void Update()
    {
        timer += Time.deltaTime;

        // t가 0에서 1로 가는 진행도. 1이 되면 수명이 끝난 것
        float t = timer / fadeTime;

        // 진행도에 따라 알파만 0으로 떨어뜨린다 (색은 유지)
        Color c = startColor;
        c.a = Mathf.Lerp(startColor.a, 0f, t);
        sr.color = c;

        // 다 사라졌으면 오브젝트를 제거한다. 안 지우면 잔상이 계속 쌓인다
        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
