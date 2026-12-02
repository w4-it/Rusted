
using UnityEngine;
using UnityEngine.SceneManagement;

public class ObjectStartTrigger : MonoBehaviour
{
    [Header("Object Movement")]
    [SerializeField] private ObjectLoopMovement targetObject;

    [Header("Main Menu Trigger")]
    [SerializeField] private bool useMainMenuTrigger = true;
    [SerializeField] private float activateDelay = 2f;

    [Header("Interaction")]
    [SerializeField] private Transform interactionPosition;
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private KeyCode interactionKey = KeyCode.E;

    [Header("Scene Settings")]
    [SerializeField] private string mainSceneName = "MainMenu";

    private Transform player;

    private bool hasTouched = false;
    private bool isMainMenuTriggerActivated = false;

    private float timer = 0f;

    private void Update()
    {
        if (!useMainMenuTrigger)
            return;

        // 플레이어가 한 번이라도 닿았다면 대기 시간 계산
        if (hasTouched && !isMainMenuTriggerActivated)
        {
            timer += Time.deltaTime;

            if (timer >= activateDelay)
            {
                isMainMenuTriggerActivated = true;
                Debug.Log("메인 화면 이동 트리거 활성화!");
            }
        }

        // 활성화되지 않았거나 플레이어가 없으면 종료
        if (!isMainMenuTriggerActivated || player == null)
            return;

        // 상호작용 위치 지정
        Vector3 targetPosition = interactionPosition != null
            ? interactionPosition.position
            : transform.position;

        float distance = Vector2.Distance(
            player.position,
            targetPosition
        );

        // 지정한 위치에서 E키 입력
        if (distance <= interactionRange &&
            Input.GetKeyDown(interactionKey))
        {
            SceneManager.LoadScene(mainSceneName);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        // 기존 기능: 오브젝트 이동 시작
        if (targetObject != null)
        {
            targetObject.StartMovement();
        }

        // 메인 화면 이동 기능
        if (useMainMenuTrigger && !hasTouched)
        {
            hasTouched = true;
            player = other.transform;
            timer = 0f;

            Debug.Log("메인 화면 이동 트리거 대기 시작!");
        }
    }

    // 메인 화면 이동 기능 활성화 / 비활성화
    public void SetMainMenuTriggerActive(bool value)
    {
        useMainMenuTrigger = value;

        if (!value)
        {
            hasTouched = false;
            isMainMenuTriggerActivated = false;
            player = null;
            timer = 0f;
        }
    }
}
