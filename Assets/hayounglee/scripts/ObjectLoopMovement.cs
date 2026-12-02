
using UnityEngine;

public class ObjectLoopMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 3f;

    [Header("Loop")]
    [SerializeField] private bool useLoop = true;
    [SerializeField] private float endX = 10f;

    [Header("Random Y Position")]
    [SerializeField] private bool useRandomY = true;
    [SerializeField] private float minY = -3f;
    [SerializeField] private float maxY = 3f;

    [Header("Trigger")]
    [SerializeField] private bool useTrigger = true;
    [SerializeField] private string triggerTag = "StartTrigger";

    private Vector3 startPosition;
    private bool isMoving = false;

    void Start()
    {
        // 처음 위치 저장
        startPosition = transform.position;

        // Y좌표 무작위 설정
        if (useRandomY)
        {
            startPosition.y = Random.Range(minY, maxY);
            transform.position = startPosition;
        }

        // 트리거를 사용하지 않으면 즉시 이동
        isMoving = !useTrigger;
    }

    void Update()
    {
        if (!isMoving)
            return;

        // X축 이동
        float nextX = transform.position.x + speed * Time.deltaTime;

        // 목표 좌표 도달
        if (nextX >= endX)
        {
            if (useLoop)
            {
                // 처음 위치로 복귀
                transform.position = startPosition;
            }
            else
            {
                // 끝 좌표에서 정지
                transform.position = new Vector3(
                    endX,
                    transform.position.y,
                    transform.position.z
                );

                isMoving = false;
            }

            return;
        }

        transform.position = new Vector3(
            nextX,
            transform.position.y,
            transform.position.z
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!useTrigger || isMoving)
            return;

        if (other.CompareTag(triggerTag))
        {
            isMoving = true;
        }
    }
}
