using UnityEngine;

/// <summary>
/// 턴 시작 시 유닛의 전투 자원을 갱신하는 규칙의 기반 클래스입니다.
/// 피로도 회복 방식과 흐름 시작값을 전투 규칙 단위로 교체할 수 있게 합니다.
/// </summary>
public abstract class TurnResourceRule : ScriptableObject
{
    public abstract void ApplyTurnStartResources(Unit unit);
    public abstract void RecoverFatigue(Unit unit);
    public abstract int GetStartingFlow(Unit unit);
}

/// <summary>
/// 기본 피로도 회복량과 기본 흐름값을 적용하는 전투 자원 규칙입니다.
/// 유닛의 스탯 프로필에 저장된 회복량을 사용해 현재 피로도를 회복합니다.
/// </summary>
public class DefaultTurnResourceRule : TurnResourceRule
{
    [SerializeField, Min(0)] private int startingFlow = 100;

    public override void ApplyTurnStartResources(Unit unit)
    {
        if (unit == null)
            return;

        RecoverFatigue(unit);
        unit.currentFlow = GetStartingFlow(unit);
    }

    public override void RecoverFatigue(Unit unit)
    {
        if (unit == null)
            return;

        int recovery = Mathf.Max(0, unit.fatigueRecovery);
        unit.currentFatigue = Mathf.Min(unit.maxFatigue, unit.currentFatigue + recovery);
    }

    public override int GetStartingFlow(Unit unit)
    {
        return startingFlow;
    }
}
