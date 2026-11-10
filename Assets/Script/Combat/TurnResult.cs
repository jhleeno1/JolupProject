using System.Collections.Generic;

/// <summary>
/// 비주얼 이벤트의 종류를 정의합니다.
/// 로직 계산 결과를 비주얼 순차 재생에 사용하기 위한 타입 구분입니다.
/// </summary>
public enum VisualEventType
{
    Attack,             // 공격 모션 재생
    Defend,             // 방어 모션 재생
    NoDefense,          // 수비 행동 없음 메시지
    DamageDealt,        // 데미지 적용 + 피격 모션
    FlowLost,           // 흐름 차감 메시지
    Draw,               // 무승부 (공격=방어) 메시지
    FatigueExhausted,   // 피로도 소진으로 턴 종료
    FlowDepleted,       // 흐름 소진으로 턴 종료
    TargetDead,         // 타겟 사망으로 턴 종료
    ActionCycleEnd,     // 공방 사이클 종료 (딜레이용)
    Message,            // 일반 메시지
    DefenseSucceeded    // 흐름 손실량과 무관한 방어 성공 결과
}

/// <summary>
/// 하나의 비주얼 이벤트 데이터입니다.
/// ExecuteTurnLogic에서 생성되어 PlayTurnVisuals에서 소비됩니다.
/// </summary>
public class VisualEvent
{
    public VisualEventType type;
    public Unit sourceUnit;         // 이 이벤트의 주체 유닛
    public Unit targetUnit;         // 이 이벤트의 대상 유닛
    public int value;               // 데미지, 흐름 차감 값 등
    public int atkValue;            // 공격 값 (공방 비교 표시용)
    public int defValue;            // 방어 값 (공방 비교 표시용)
    public string message;          // UI 디버그 텍스트 메시지
    public ActionInstance actionInstance; // 관련 액션 인스턴스

    // 이 이벤트 시점에서의 유닛 UI 표시용 스냅샷
    public int sourceHp;
    public int sourceFatigue;
    public int sourceFlow;
    public int sourceShield;
    public int targetHp;
    public int targetFatigue;
    public int targetFlow;
    public int targetShield;

    public VisualEvent(VisualEventType type, string message = "")
    {
        this.type = type;
        this.message = message;
    }
}

/// <summary>
/// 한 턴의 전체 로직 결과를 담는 데이터 컨테이너입니다.
/// ExecuteTurnLogic()에서 생성되어 PlayTurnVisuals()에서 순차 재생됩니다.
/// </summary>
public class TurnResult
{
    public Unit activeUnit;         // 턴의 주체 (공격자)
    public Unit targetUnit;         // 턴의 대상 (방어자)
    public List<VisualEvent> events = new List<VisualEvent>();
}
