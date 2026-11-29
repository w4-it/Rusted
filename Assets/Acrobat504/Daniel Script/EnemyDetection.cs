
using UnityEngine;

// 적이 플레이어를 발견했는지 판정하는 컴포넌트.
// 거리에 따라 "의심"과 "발견" 두 단계로 나뉘고, 필요하면 벽에 가렸는지도 확인한다.
// EnemyController는 여기서 나온 결과만 읽어서 행동을 정한다.
public class EnemyDetection : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    // 감지를 시작하는 기준점. 비워두면 자기 자신의 위치를 쓴다.
    // 눈높이에 빈 오브젝트를 두고 지정하면 시야 판정이 자연스러워진다
    [Header("Detection Origin")]
    [SerializeField] private Transform detectionOrigin;

    [Header("Detection Range")]
    [SerializeField, Min(0f)] private float suspicionDistance = 8f;  // 의심 범위(넓음)
    [SerializeField, Min(0f)] private float detectionDistance = 4f;  // 발견 범위(좁음)

    // 기준선보다 아래에 있는 대상도 감지할지. 꺼두면 위쪽 반원만 본다
    [Header("Direction Settings")]
    [SerializeField] private bool detectBelow = false;

    [Header("Line of Sight")]
    [SerializeField] private bool requireLineOfSight = false;  // 켜면 벽에 가린 대상은 발견하지 못한다
    [SerializeField] private LayerMask obstacleMask;           // 시야를 가로막는 것으로 칠 레이어

    public Transform Target => target;

    public float DetectionDistance => detectionDistance;
    public float SuspicionDistance => suspicionDistance;

    public bool IsSuspicious { get; private set; }
    public bool IsDetected { get; private set; }

    protected Vector2 Origin =>
        detectionOrigin != null
            ? detectionOrigin.position
            : transform.position;

    protected virtual void Update()
    {
        // 대상이 지정되지 않았으면 아무것도 감지하지 않는다
        if (target == null)
        {
            IsSuspicious = false;
            IsDetected = false;
            return;
        }

        bool suspicious = IsInsideRange(
            target.position,
            suspicionDistance
        );

        bool detected = IsInsideRange(
            target.position,
            detectionDistance
        );

        // 한 번 발견하면 계속 발견 상태로 남는다. 숨어도 추격을 포기하지 않는다
        if (detected && (!requireLineOfSight || HasLineOfSight(target.position)))
        {
            IsDetected = true;
        }

        // 아직 발견하지 못한 동안에만 의심 상태가 바뀐다
        if (!IsDetected)
        {
            IsSuspicious = suspicious;
        }
    }

    // 대상이 지정한 반경 안에 있는지 확인한다
    protected bool IsInsideRange(Vector2 targetPosition, float radius)
    {
        Vector2 offset = targetPosition - Origin;

        // 기준선 아래에 있는 대상은 감지하지 않음
        if (!detectBelow && offset.y < 0f)
        {
            return false;
        }

        // 제곱끼리 비교해서 제곱근 계산을 생략한다
        return offset.sqrMagnitude <= radius * radius;
    }

    // 대상까지 시야가 트여 있는지 레이캐스트로 확인한다
    protected bool HasLineOfSight(Vector2 targetPosition)
    {
        Vector2 origin = Origin;
        Vector2 offset = targetPosition - origin;
        float distance = offset.magnitude;

        // 거의 겹쳐 있으면 가릴 것이 없다고 본다
        if (distance <= 0.01f)
            return true;

        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            offset / distance,
            distance,
            obstacleMask
        );

        // 가로막은 것이 없으면 시야가 트인 것
        return hit.collider == null;
    }

    // 코드에서 감지 범위를 바꿀 때 쓴다. 발견 범위가 의심 범위를 넘지 않도록 강제한다
    protected void SetDetectionRanges(float suspicion, float detect)
    {
        suspicionDistance = Mathf.Max(0f, suspicion);
        detectionDistance = Mathf.Clamp(detect, 0f, suspicionDistance);
    }

    // 인스펙터에서 값을 고칠 때마다 호출된다. 발견 범위가 의심 범위보다 커지는 것을 막는다
    private void OnValidate()
    {
        suspicionDistance = Mathf.Max(0f, suspicionDistance);

        detectionDistance = Mathf.Clamp(
            detectionDistance,
            0f,
            suspicionDistance
        );
    }

    // 씬 뷰에서 이 오브젝트를 선택했을 때 감지 범위를 그려준다
    protected virtual void OnDrawGizmosSelected()
    {
        Vector2 origin = Origin;

        DrawDetectionRange(
            origin,
            suspicionDistance,
            Color.yellow
        );

        DrawDetectionRange(
            origin,
            detectionDistance,
            Color.red
        );

        // 시야 판정을 쓰는 경우, 지금 가려져 있는지를 선 색으로 보여준다
        if (requireLineOfSight && target != null)
        {
            bool blocked = !HasLineOfSight(target.position);

            Gizmos.color = blocked ? Color.gray : Color.green;
            Gizmos.DrawLine(origin, target.position);
        }
    }

    // 감지 범위를 원(또는 반원)으로 그린다
    private void DrawDetectionRange(
        Vector2 origin,
        float radius,
        Color color
    )
    {
        Gizmos.color = color;

        int segments = 64;

        // 아래쪽을 보지 않는 설정이면 위쪽 반원만 그린다
        int maxAngle = detectBelow ? 360 : 180;

        Vector3 previousPoint = origin + Vector2.right * radius;

        // 짧은 직선을 여러 개 이어붙여 곡선을 만든다
        for (int i = 1; i <= segments * maxAngle / 360; i++)
        {
            float angle = (float)i / segments * 360f
                          * (maxAngle / 360f);

            float radian = angle * Mathf.Deg2Rad;

            Vector3 currentPoint = origin + new Vector2(
                Mathf.Cos(radian),
                Mathf.Sin(radian)
            ) * radius;

            Gizmos.DrawLine(previousPoint, currentPoint);

            previousPoint = currentPoint;
        }

        // 반원일 때 기준선 표시
        if (!detectBelow)
        {
            Gizmos.DrawLine(
                origin + Vector2.left * radius,
                origin + Vector2.right * radius
            );
        }
    }
}
