// 적 AI의 행동 상태 목록.
// EnemyController가 이 값에 따라 매 프레임 다른 행동을 실행한다.
public enum EnemyState
{
    Idle,        // 평상시. 플레이어를 아직 발견하지 못한 상태
    Suspicious,  // 뭔가 감지했지만 아직 확신하지 못한 상태
    Detected,    // 플레이어를 확실히 발견한 상태. 추격을 시작한다
    Attack,      // 공격 사정거리 안에 들어와 공격 중인 상태
    Dead         // 사망. 더 이상 행동하지 않는다
}
