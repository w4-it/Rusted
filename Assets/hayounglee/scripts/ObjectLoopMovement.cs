
using UnityEngine;

public class ObjectLoopMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 3f;

    [Header("Loop")]
    [SerializeField] private bool useLoop = true;
    [SerializeField] private float endX = 350f;

    [Header("Random Y Position")]
    [SerializeField] private bool useRandomY = true;
    [SerializeField] private float minY = -3f;
    [SerializeField] private float maxY = 3f;

    [Header("Trigger")]
    [SerializeField] private bool useTrigger = true;

    private Vector3 startPosition;
    private bool isMoving = false;

    private float moveDirection;

    private void Start()
    {
        // 처음 위치 저장
        startPosition = transform.position;

        // Y좌표 무작위 설정
        if (useRandomY)
        {
            startPosition.y = Random.Range(minY, maxY);
            transform.position = startPosition;
        }

        // 이동 방향 결정
        moveDirection = Mathf.Sign(endX - startPosition.x);

        // 트리거를 사용하지 않으면 즉시 이동
        isMoving = !useTrigger;
    }

    private void Update()
    {
        if (!isMoving)
            return;

        // 목표 위치 계산
        Vector3 targetPosition = new Vector3(
            endX,
            transform.position.y,
            transform.position.z
        );

        // 목표 지점까지 부드럽게 이동
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            speed * Time.deltaTime
        );

        // 목표 지점 도달 확인
        if (Mathf.Approximately(transform.position.x, endX))
        {
            if (useLoop)
            {
                // 처음 위치로 복귀
                transform.position = startPosition;
            }
            else
            {
                // 이동 완전 정지
                transform.position = targetPosition;
                isMoving = false;
            }
        }
    }

    // 외부 트리거에서 호출
    public void StartMovement()
    {
        if (!useTrigger || isMoving)
            return;

        isMoving = true;
        Debug.Log("이동 시작!");
    }
}
