using UnityEngine;

/// <summary>
/// 유물 효과의 추상 클래스입니다. ActionEffect와 비슷한 구조로 설계되었습니다.
/// </summary>
public abstract class RelicEffect : ScriptableObject
{
    public enum RelicTriggerTiming
    {
        OnEquip,          // 획득 시 즉시 (예: 최대 체력 +10)
        OnNodeEntered,    // 방(노드)에 진입할 때
        OnStageFinished,  // 스테이지 클리어 시
        OnBattleStarted,  // 전투가 시작될 때
        OnTurnStarted,    // 턴이 시작될 때 (첫 턴, n번째 턴 판별 가능)
        OnTurnEnded,      // 턴이 종료될 때
        OnActionExecuted, // 행동(공격/수비) 처리가 끝난 후
        OnUnitDied,       // 유닛이 사망할 때
        OnBattleEnded     // 전투가 끝났을 때
    }

    [Tooltip("이 유물 효과가 발동할 시점을 결정합니다.")]
    public RelicTriggerTiming timing;

    /// <summary>
    /// 이벤트가 발생하면 RelicManager가 호출하는 함수입니다.
    /// </summary>
    /// <param name="ownerRelic">효과를 호출하는 원본 유물 정보</param>
    /// <param name="args">이벤트마다 다르게 넘어오는 가변 파라미터 (예: 공격자, 방어자, 턴 수 등)</param>
    public abstract void ApplyEffect(Relic ownerRelic, params object[] args);
}