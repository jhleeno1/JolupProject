using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 턴 시작 시 유닛의 전투 자원을 갱신하는 규칙의 기반 클래스입니다.
/// 피로도 회복 방식과 흐름 시작값을 전투 규칙 단위로 교체할 수 있게 합니다.
/// </summary>
public abstract class TurnResourceRule : ScriptableObject
{
    public abstract void ApplyTurnStartResources(Unit unit);
    public abstract void RecoverFatigue(Unit unit);
    public abstract int GetStartingFlow(Unit unit);

    /// <summary>
    /// 모든 유닛의 턴 처리가 끝난 시점에 자원 규칙을 적용합니다.
    /// 규칙 에셋이 전투 주기의 마무리 처리를 담당할 수 있게 합니다.
    /// </summary>
    public virtual void ApplyAllTurnsEndedResources(IEnumerable<Unit> units)
    {
    }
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

/// <summary>
/// 전체 턴 종료 시 지난 피로도 소모량에 따라 피로도를 회복하는 전투 자원 규칙입니다.
/// 회복량 곡선과 흐름 시작값을 에셋 설정으로 관리합니다.
/// </summary>
[CreateAssetMenu(fileName = "TurnResourceRule_FatigueRecoveryBySpentAmount", menuName = "ScriptableObjects/Combat/Turn Resource Rule/Fatigue Recovery By Spent Amount")]
public class TurnResourceRule_FatigueRecoveryBySpentAmount : TurnResourceRule
{
    // 턴 시작 시 유닛에게 부여할 흐름 초기값입니다.
    [Tooltip("턴 시작 시 유닛에게 부여할 흐름 초기값입니다.")]
    [SerializeField, Min(0)] private int startingFlow = 100;

    // 지난 피로도 소모량이 0일 때 적용할 턴 종료 피로도 회복량입니다.
    [Tooltip("지난 피로도 소모량이 0일 때 적용할 턴 종료 피로도 회복량입니다.")]
    [SerializeField, Min(0)] private int noSpendRecovery = 20;

    // 기준 회복량에 도달하는 피로도 소모량입니다.
    [Tooltip("기준 회복량에 도달하는 피로도 소모량입니다.")]
    [SerializeField, Min(1)] private int referenceSpend = 20;

    // 기준 소모량만큼 피로도를 사용했을 때 적용할 회복량입니다.
    [Tooltip("기준 소모량만큼 피로도를 사용했을 때 적용할 회복량입니다.")]
    [SerializeField, Min(0)] private int referenceRecovery = 10;

    // 소모량 증가로 회복량이 낮아질 때 보장할 최소 회복량입니다.
    [Tooltip("소모량 증가로 회복량이 낮아질 때 보장할 최소 회복량입니다.")]
    [SerializeField, Min(0)] private int minimumRecovery = 7;

    /// <summary>
    /// 유닛 턴 시작 시 사용할 흐름 값을 적용합니다.
    /// 턴 종료 회복 규칙과 턴 시작 흐름 규칙을 같은 자원 규칙 에셋에서 관리합니다.
    /// </summary>
    public override void ApplyTurnStartResources(Unit unit)
    {
        if (unit == null)
            return;

        unit.currentFlow = GetStartingFlow(unit);
    }

    /// <summary>
    /// 개별 피로도 회복 요청을 수신합니다.
    /// 이 규칙의 피로도 회복은 전체 턴 종료 시점의 일괄 처리로 관리됩니다.
    /// </summary>
    public override void RecoverFatigue(Unit unit)
    {
    }

    /// <summary>
    /// 유닛 턴 시작에 적용할 흐름 시작값을 반환합니다.
    /// 에셋 설정값을 통해 전투별 흐름 시작 기준을 조정할 수 있습니다.
    /// </summary>
    public override int GetStartingFlow(Unit unit)
    {
        return startingFlow;
    }

    /// <summary>
    /// 전투 필드의 생존 유닛에게 지난 소모량 기준 피로도 회복을 일괄 적용합니다.
    /// 각 유닛의 회복 처리 후 다음 계산을 위한 소모량 기록을 정리합니다.
    /// </summary>
    public override void ApplyAllTurnsEndedResources(IEnumerable<Unit> units)
    {
        if (units == null)
            return;

        foreach (Unit unit in units)
        {
            RecoverFatigueAtTurnEnd(unit);
        }
    }

    /// <summary>
    /// 유닛 한 명의 지난 피로도 소모량을 읽고 계산된 회복량을 현재 피로도에 적용합니다.
    /// 피로도 상한은 유닛의 최대 피로도를 기준으로 유지합니다.
    /// </summary>
    private void RecoverFatigueAtTurnEnd(Unit unit)
    {
        if (unit == null || unit.isDead)
            return;

        int recovery = CalculateRecoveryAmount(unit.SpentFatigueSinceLastResourceRefresh);
        unit.currentFatigue = Mathf.Min(unit.maxFatigue, unit.currentFatigue + recovery);
        unit.ClearTrackedFatigueSpent();
    }

    /// <summary>
    /// 지난 피로도 소모량을 기준으로 턴 종료 회복량을 계산합니다.
    /// 기준 소모량까지는 선형 보간을 사용하고 최종 회복량에는 최소값을 적용합니다.
    /// </summary>
    public int CalculateRecoveryAmount(int spentFatigue)
    {
        int spend = Mathf.Max(0, spentFatigue);
        float progress = spend / (float)referenceSpend;
        float recovery = noSpendRecovery + (referenceRecovery - noSpendRecovery) * progress;
        return Mathf.Max(minimumRecovery, Mathf.RoundToInt(recovery));
    }
}
