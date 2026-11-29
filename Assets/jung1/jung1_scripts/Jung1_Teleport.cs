using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Jung1_Teleport : MonoBehaviour
{
    [SerializeField]
    Vector2 location = new Vector2(-34, 83);

    public Image blackimage;
    public Transform player;

    [SerializeField]
    float speed = 0.05f;

    public Jung1_BackGroundFallow backGroundFallow;

    // 체력 UI
    public HeartUI heartUI;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            StartCoroutine(ImageRender());
        }
    }

    IEnumerator ImageRender()
    {
        float currentAlpha = 0.0f;

        // 화면을 검게 전환
        while (currentAlpha <= 1.0f)
        {
            currentAlpha += Time.deltaTime * speed;

            blackimage.color = new Color(0f, 0f, 0f, currentAlpha);

            yield return null;
        }

        jung1_playerMove.isMove = false;

        yield return new WaitForSeconds(0.5f);

        // 플레이어 이동
        player.position = location;

        // 플레이어 체력 최대 회복
        EntityHealth health = player.GetComponent<EntityHealth>();

        if (health != null)
        {
            health.HealFull();
        }

        // 체력 UI 즉시 갱신
        if (heartUI != null)
        {
            heartUI.ForceRefresh();
        }

        yield return new WaitForSeconds(0.5f);

        // 카메라 위치 조정
        if (backGroundFallow != null)
        {
            backGroundFallow.Invoke(nameof(backGroundFallow.SetBasicLocation), 1f);
            Debug.Log("located");
        }

        // 화면을 다시 밝게 전환
        while (currentAlpha > 0.0f)
        {
            currentAlpha -= Time.deltaTime * speed;

            if (currentAlpha < 0)
                currentAlpha = 0.0f;

            blackimage.color = new Color(0f, 0f, 0f, currentAlpha);

            yield return null;
        }

        jung1_playerMove.isMove = true;
    }
}