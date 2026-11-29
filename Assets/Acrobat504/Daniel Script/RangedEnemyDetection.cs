
using UnityEngine;

// 원거리 적 전용 감지기.
// 기본 감지에 더해 "플레이어가 너무 가까이 붙었는지"를 추가로 판정한다.
// 근접 적보다 넓은 범위를 기본값으로 쓴다.
public class RangedEnemyDetection : EnemyDetection
{
    [Header("Ranged - Keep Distance")]
    [Tooltip("이 거리보다 플레이어가 가까우면 IsTooClose = true (후퇴/견제 트리거용)")]
    [SerializeField, Min(0f)] private float tooCloseDistance = 3f;

    public bool IsTooClose { get; private set; }

    // 컴포넌트를 처음 붙일 때 원거리에 맞는 넓은 범위로 초기화한다
    private void Reset()
    {
        SetDetectionRanges(suspicion: 12f, detect: 8f);
    }

    protected override void Update()
    {
        // 기본 감지 판정을 먼저 돌린다
        base.Update();

        UpdateTooClose();
    }

    private void UpdateTooClose()
    {
        // 아직 발견하지 못한 상태라면 거리와 무관하게 false로 둔다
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

        // 너무 가까운 거리를 자홍색 원으로 표시한다
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, tooCloseDistance);
    }
}
