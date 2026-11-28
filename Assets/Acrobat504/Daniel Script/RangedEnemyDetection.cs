
using UnityEngine;

public class RangedEnemyDetection : EnemyDetection
{
    [Header("Ranged - Keep Distance")]
    [Tooltip("이 거리보다 플레이어가 가까우면 IsTooClose = true (후퇴/견제 트리거용)")]
    [SerializeField, Min(0f)] private float tooCloseDistance = 3f;

    public bool IsTooClose { get; private set; }

    private void Reset()
    {
        SetDetectionRanges(suspicion: 12f, detect: 8f);
    }

    protected override void Update()
    {
        base.Update();

        UpdateTooClose();
    }

    private void UpdateTooClose()
    {
        if (Target == null || !IsDetected)
        {
            IsTooClose = false;
            return;
        }

        IsTooClose = IsInsideRange(Target.position, tooCloseDistance);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        if (tooCloseDistance <= 0f)
            return;

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, tooCloseDistance);
    }
}
