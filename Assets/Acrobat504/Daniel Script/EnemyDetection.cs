
using UnityEngine;

// 적이 플레이어를 발견했는지 판정하는 컴포넌트.
// 의심과 발견 두 단계로 나뉘며, 필요하면 벽에 가렸는지도 확인한다.
public class EnemyDetection : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Detection Origin")]
    [SerializeField] private Transform detectionOrigin;

    [Header("Detection Range")]
    [SerializeField, Min(0f)] private float suspicionDistance = 8f;
    [SerializeField, Min(0f)] private float detectionDistance = 4f;

    [Header("Direction Settings")]
    [SerializeField] private bool detectBelow = false;

    [Header("Line of Sight")]
    [SerializeField] private bool requireLineOfSight = false;
    [SerializeField] private LayerMask obstacleMask;

    private EntityHealth targetHealth;

    public Transform Target => target;

    public float DetectionDistance => detectionDistance;
    public float SuspicionDistance => suspicionDistance;

    public bool IsSuspicious { get; private set; }
    public bool IsDetected { get; private set; }

    protected Vector2 Origin =>
        detectionOrigin != null
            ? detectionOrigin.position
            : transform.position;

    private void Awake()
    {
        RefreshTargetHealth();
    }

    protected virtual void Update()
    {
        // 타깃이 없으면 감지 상태 초기화
        if (target == null)
        {
            targetHealth = null;
            ResetDetection();
            return;
        }

        // 체력 컴포넌트가 바뀌었거나 아직 찾지 못했다면 다시 확인
        if (targetHealth == null)
        {
            RefreshTargetHealth();
        }

        // 체력 컴포넌트가 없으면 감지하지 않음
        if (targetHealth == null)
        {
            ResetDetection();
            return;
        }

        // 플레이어가 죽었다면 감지 상태 초기화
        if (targetHealth.isDeath)
        {
            ResetDetection();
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

        // 발견 범위에 들어오고 시야가 확보되면 발견 상태
        if (detected &&
            (!requireLineOfSight || HasLineOfSight(target.position)))
        {
            IsDetected = true;
        }

        // 아직 발견하지 못한 동안에만 의심 상태 갱신
        if (!IsDetected)
        {
            IsSuspicious = suspicious;
        }
    }

    // 타깃의 체력 컴포넌트 가져오기
    private void RefreshTargetHealth()
    {
        targetHealth = target != null
            ? target.GetComponentInParent<EntityHealth>()
            : null;
    }

    // 감지 상태 초기화
    public void ResetDetection()
    {
        IsSuspicious = false;
        IsDetected = false;
    }

    // 대상이 지정한 반경 안에 있는지 확인
    protected bool IsInsideRange(
        Vector2 targetPosition,
        float radius)
    {
        Vector2 offset = targetPosition - Origin;

        // 기준선 아래에 있는 대상은 감지하지 않음
        if (!detectBelow && offset.y < 0f)
        {
            return false;
        }

        return offset.sqrMagnitude <= radius * radius;
    }

    // 대상까지 시야가 트여 있는지 확인
    protected bool HasLineOfSight(Vector2 targetPosition)
    {
        Vector2 origin = Origin;
        Vector2 offset = targetPosition - origin;
        float distance = offset.magnitude;

        if (distance <= 0.01f)
            return true;

        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            offset / distance,
            distance,
            obstacleMask
        );

        return hit.collider == null;
    }

    // 감지 범위 변경
    protected void SetDetectionRanges(
        float suspicion,
        float detect)
    {
        suspicionDistance = Mathf.Max(0f, suspicion);

        detectionDistance = Mathf.Clamp(
            detect,
            0f,
            suspicionDistance
        );
    }

    private void OnValidate()
    {
        suspicionDistance = Mathf.Max(0f, suspicionDistance);

        detectionDistance = Mathf.Clamp(
            detectionDistance,
            0f,
            suspicionDistance
        );
    }

    // 감지 범위 표시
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

        if (requireLineOfSight && target != null)
        {
            bool blocked = !HasLineOfSight(target.position);

            Gizmos.color = blocked ? Color.gray : Color.green;

            Gizmos.DrawLine(
                origin,
                target.position
            );
        }
    }

    // 감지 범위 원 또는 반원 그리기
    private void DrawDetectionRange(
        Vector2 origin,
        float radius,
        Color color)
    {
        Gizmos.color = color;

        int segments = 64;
        int maxAngle = detectBelow ? 360 : 180;

        Vector3 previousPoint =
            origin + Vector2.right * radius;

        for (int i = 1; i <= segments * maxAngle / 360; i++)
        {
            float angle =
                (float)i / segments * 360f *
                (maxAngle / 360f);

            float radian = angle * Mathf.Deg2Rad;

            Vector3 currentPoint = origin + new Vector2(
                Mathf.Cos(radian),
                Mathf.Sin(radian)
            ) * radius;

            Gizmos.DrawLine(
                previousPoint,
                currentPoint
            );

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
