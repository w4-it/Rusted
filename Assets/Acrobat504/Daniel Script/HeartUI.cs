
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HeartUI : MonoBehaviour
{
    public EntityStat entityStat;
    public List<HeartList> heartList = new();

    public float updateDelay = 0.15f;

    int displayedHealth;
    Coroutine updateCoroutine;

    void Start()
    {
        displayedHealth = entityStat.currentHealth;

        entityStat.OnHealthChanged += UpdateHealth;

        RefreshUI(displayedHealth);
    }

    void OnDestroy()
    {
        if (entityStat != null)
            entityStat.OnHealthChanged -= UpdateHealth;
    }

    void UpdateHealth(int previousHealth, int newHealth)
    {
        if (updateCoroutine != null)
            StopCoroutine(updateCoroutine);

        updateCoroutine = StartCoroutine(UpdateHealthCoroutine(newHealth));
    }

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

    void RefreshUI(int health)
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
