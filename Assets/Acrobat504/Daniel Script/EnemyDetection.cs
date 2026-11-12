
using UnityEngine;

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

    public Transform Target => target;

    public bool IsSuspicious { get; private set; }
    public bool IsDetected { get; private set; }

    private Vector2 Origin =>
        detectionOrigin != null
            ? detectionOrigin.position
            : transform.position;

    private void Update()
    {
        if (target == null)
        {
            IsSuspicious = false;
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

        if (detected)
        {
            IsDetected = true;
        }

        if (!IsDetected)
        {
            IsSuspicious = suspicious;
        }
    }

    private bool IsInsideRange(Vector2 targetPosition, float radius)
    {
        Vector2 offset = targetPosition - Origin;

        // 기준선 아래에 있는 대상은 감지하지 않음
        if (!detectBelow && offset.y < 0f)
        {
            return false;
        }

        return offset.sqrMagnitude <= radius * radius;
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

    private void OnDrawGizmosSelected()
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
    }

    private void DrawDetectionRange(
        Vector2 origin,
        float radius,
        Color color
    )
    {
        Gizmos.color = color;

        int segments = 64;
        int maxAngle = detectBelow ? 360 : 180;

        Vector3 previousPoint = origin + Vector2.right * radius;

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
