
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 하트 여러 개로 체력바를 구성하는 구버전 UI.
// 하트 1개가 체력 2칸을 담당한다(꽉참 = 2, 반칸 = 1, 빈칸 = 0).
// 체력이 한 번에 여러 칸 줄어도 바로 반영하지 않고 한 칸씩 차례로 깎아 보여준다.
public class HeartUI : MonoBehaviour
{
    // 체력을 읽어올 대상
    public EntityStat entityStat;

    // 왼쪽부터 순서대로 넣어둔 하트 칸 목록
    public List<HeartList> heartList = new();

    // 한 칸이 줄어드는 사이의 간격(초). 값이 클수록 천천히 깎인다
    public float updateDelay = 0.15f;

    // 지금 화면에 그려져 있는 체력. 실제 체력과 다를 수 있다(연출 중일 때)
    int displayedHealth;

    // 깎는 연출을 돌리고 있는 코루틴. 중복 실행을 막기 위해 들고 있는다
    Coroutine updateCoroutine;

    void Start()
    {
        displayedHealth = entityStat.currentHealth;

        // 체력이 바뀔 때마다 통보받도록 등록한다
        entityStat.OnHealthChanged += UpdateHealth;

        RefreshUI(displayedHealth);
    }

    void OnDestroy()
    {
        // 등록을 해제하지 않으면 사라진 UI를 계속 호출하려다 에러가 난다
        if (entityStat != null)
            entityStat.OnHealthChanged -= UpdateHealth;
    }

    // 체력이 바뀌었을 때 호출된다
    void UpdateHealth(int previousHealth, int newHealth)
    {
        // 이전 연출이 아직 돌고 있으면 멈추고 새로 시작한다
        if (updateCoroutine != null)
            StopCoroutine(updateCoroutine);

        updateCoroutine = StartCoroutine(UpdateHealthCoroutine(newHealth));
    }

    // 현재 표시값에서 목표값까지 한 칸씩 움직이는 연출
    IEnumerator UpdateHealthCoroutine(int targetHealth)
    {
        while (displayedHealth != targetHealth)
        {
            // 목표보다 많으면 줄이고, 적으면 늘린다(회복도 같은 방식으로 처리된다)
            displayedHealth += displayedHealth > targetHealth ? -1 : 1;

            RefreshUI(displayedHealth);

            yield return new WaitForSeconds(updateDelay);
        }

        updateCoroutine = null;
    }

    // 주어진 체력값에 맞춰 하트들의 그림을 다시 칠한다
    void RefreshUI(int health)
    {
        for (int i = 0; i < heartList.Count; i++)
        {
            // i번째 하트가 담당하는 체력 구간(2칸)에서 몇 칸이 남았는지 구한다.
            // 예를 들어 체력이 3이면 0번 하트는 2(꽉참), 1번 하트는 1(반칸)이 된다
            int heartHealth = Mathf.Clamp(health - i * 2, 0, 2);

            switch (heartHealth)
            {
                case 2:
                    heartList[i].setFull();
                    break;

                case 1:
                    heartList[i].setHalf();
                    break;

                case 0:
                    heartList[i].setEmpty();
                    break;
            }
        }
    }
}
