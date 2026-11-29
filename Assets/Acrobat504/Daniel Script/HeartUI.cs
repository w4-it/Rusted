using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 하트 여러 개로 체력바를 구성하는 UI.
// 하트 1개가 체력 2칸을 담당한다(꽉참 = 2, 반칸 = 1, 빈칸 = 0).
// 체력이 한 번에 여러 칸 줄어도 바로 반영하지 않고 한 칸씩 차례로 깎아 보여준다.
public class HeartUI : MonoBehaviour
{
    // 체력을 읽어올 대상
    public EntityStat entityStat;

    // 왼쪽부터 순서대로 넣어둔 하트 칸 목록
    public List<HeartList> heartList = new();

    // 한 칸이 줄어드는 사이의 간격(초)
    public float updateDelay = 0.15f;

    // 지금 화면에 그려져 있는 체력
    int displayedHealth;

    // 체력 UI 갱신 코루틴
    Coroutine updateCoroutine;

    void Start()
    {
        displayedHealth = entityStat.currentHealth;

        // 체력이 바뀔 때마다 통보받도록 등록
        entityStat.OnHealthChanged += UpdateHealth;

        RefreshUI(displayedHealth);
    }

    void OnDestroy()
    {
        // 이벤트 등록 해제
        if (entityStat != null)
            entityStat.OnHealthChanged -= UpdateHealth;
    }

    // 체력이 바뀌었을 때 호출
    void UpdateHealth(int previousHealth, int newHealth)
    {
        if (updateCoroutine != null)
            StopCoroutine(updateCoroutine);

        updateCoroutine = StartCoroutine(UpdateHealthCoroutine(newHealth));
    }

    // 현재 표시값에서 목표값까지 한 칸씩 움직이는 연출
    IEnumerator UpdateHealthCoroutine(int targetHealth)
    {
        while (displayedHealth != targetHealth)
        {
            displayedHealth += displayedHealth > targetHealth ? -1 : 1;

            RefreshUI(displayedHealth);

            yield return new WaitForSeconds(updateDelay);
        }

        updateCoroutine = null;
    }

    // 외부에서 체력 UI를 강제로 갱신
    public void ForceRefresh()
    {
        if (updateCoroutine != null)
        {
            StopCoroutine(updateCoroutine);
            updateCoroutine = null;
        }

        displayedHealth = entityStat.currentHealth;

        RefreshUI(displayedHealth);
    }

    // 주어진 체력값에 맞춰 하트들의 그림을 다시 칠한다
    public void RefreshUI(int health)
    {
        for (int i = 0; i < heartList.Count; i++)
        {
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