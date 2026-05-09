using NUnit.Framework;
using UnityEngine;

public class CombatRuleSetTests
{
    /// <summary>
    /// 스탯 프로필이 비어 있는 유닛 데이터가 기본 전투 스탯으로 초기화되는지 확인합니다.
    /// </summary>
    [Test]
    public void UnitInit_UsesDefaultStatProfileWhenProfileIsEmpty()
    {
        UnitData unitData = ScriptableObject.CreateInstance<UnitData>();
        unitData.unitName = "default-stat-unit";
        GameObject unitObject = new GameObject("default-stat-unit");
        Unit unit = unitObject.AddComponent<Unit>();

        unit.Init(unitData);

        Assert.That(unit.maxHp, Is.EqualTo(80));
        Assert.That(unit.currentHp, Is.EqualTo(80));
        Assert.That(unit.maxFatigue, Is.EqualTo(40));
        Assert.That(unit.currentFatigue, Is.EqualTo(40));
        Assert.That(unit.fatigueRecovery, Is.EqualTo(13));

        Object.DestroyImmediate(unitObject);
        Object.DestroyImmediate(unitData);
    }

    /// <summary>
    /// 기본 턴 자원 규칙이 피로도 회복량과 시작 흐름값을 적용하는지 확인합니다.
    /// </summary>
    [Test]
    public void DefaultTurnResourceRule_RecoversFatigueAndStartsFlowAtOneHundred()
    {
        GameObject unitObject = new GameObject("resource-unit");
        Unit unit = unitObject.AddComponent<Unit>();
        unit.maxFatigue = 40;
        unit.currentFatigue = 20;
        unit.fatigueRecovery = 13;
        unit.currentFlow = 3;

        CombatRuleSet.Default.TurnResourceRule.ApplyTurnStartResources(unit);

        Assert.That(unit.currentFatigue, Is.EqualTo(33));
        Assert.That(unit.currentFlow, Is.EqualTo(100));

        Object.DestroyImmediate(unitObject);
    }

    /// <summary>
    /// 지난 피로도 소모량에 따른 턴 종료 회복 규칙이 선형 감소와 최소 회복량을 적용하는지 확인합니다.
    /// 규칙 에셋의 계산 함수가 대표 소모량별 기대 회복량을 반환하는지 검증합니다.
    /// </summary>
    [Test]
    public void TurnResourceRule_FatigueRecoveryBySpentAmount_CalculatesLinearRecoveryWithMinimum()
    {
        TurnResourceRule_FatigueRecoveryBySpentAmount rule = ScriptableObject.CreateInstance<TurnResourceRule_FatigueRecoveryBySpentAmount>();

        Assert.That(rule.CalculateRecoveryAmount(0), Is.EqualTo(20));
        Assert.That(rule.CalculateRecoveryAmount(10), Is.EqualTo(15));
        Assert.That(rule.CalculateRecoveryAmount(20), Is.EqualTo(10));
        Assert.That(rule.CalculateRecoveryAmount(30), Is.EqualTo(7));

        Object.DestroyImmediate(rule);
    }

    /// <summary>
    /// 전체 턴 종료 자원 규칙이 유닛별 지난 피로도 소모량을 기준으로 회복을 적용하는지 확인합니다.
    /// 회복 처리 후 다음 주기를 위해 소모량 기록이 정리되는지도 함께 검증합니다.
    /// </summary>
    [Test]
    public void TurnResourceRule_FatigueRecoveryBySpentAmount_RecoversUnitsAtAllTurnsEnded()
    {
        TurnResourceRule_FatigueRecoveryBySpentAmount rule = ScriptableObject.CreateInstance<TurnResourceRule_FatigueRecoveryBySpentAmount>();
        GameObject unitObject = new GameObject("spent-fatigue-unit");
        Unit unit = unitObject.AddComponent<Unit>();
        unit.maxFatigue = 100;
        unit.currentFatigue = 50;

        unit.SpendFatigue(10);
        rule.ApplyAllTurnsEndedResources(new[] { unit });

        Assert.That(unit.currentFatigue, Is.EqualTo(55));
        Assert.That(unit.SpentFatigueSinceLastResourceRefresh, Is.EqualTo(0));

        Object.DestroyImmediate(unitObject);
        Object.DestroyImmediate(rule);
    }

    /// <summary>
    /// 방어가 공격보다 우세한 첫 지점에서 기본 흐름 손실량이 적용되는지 확인합니다.
    /// </summary>
    [Test]
    public void LogFlowRule_UsesMinimumLossForAnyDefenseAdvantage()
    {
        int flowLoss = CombatRuleSet.Default.FlowRule.CalculateFlowLoss(10, 11);

        Assert.That(flowLoss, Is.EqualTo(20));
    }

    /// <summary>
    /// 방어 우위 차이가 기준값일 때 로그 흐름 규칙의 결과를 확인합니다.
    /// </summary>
    [Test]
    public void LogFlowRule_ReturnsThirtyWhenDefenseAdvantageIsFive()
    {
        int flowLoss = CombatRuleSet.Default.FlowRule.CalculateFlowLoss(10, 15);

        Assert.That(flowLoss, Is.EqualTo(30));
    }

    /// <summary>
    /// 실제 행동 사용 순서가 기준을 넘을 때 추가 피로도 소모가 누적되는지 확인합니다.
    /// </summary>
    [Test]
    public void EscalatingActionUseCostRule_AppliesIncreasingCostAfterSeventhUse()
    {
        Action action = ScriptableObject.CreateInstance<Action>();
        action.cost = 1;
        DeckAction deckAction = new DeckAction(action);
        ActionInstance instance = new ActionInstance(deckAction);

        Assert.That(CombatRuleSet.Default.ActionUseCostRule.CalculateUseCost(instance, null, 7), Is.EqualTo(1));
        Assert.That(CombatRuleSet.Default.ActionUseCostRule.CalculateUseCost(instance, null, 8), Is.EqualTo(3));
        Assert.That(CombatRuleSet.Default.ActionUseCostRule.CalculateUseCost(instance, null, 9), Is.EqualTo(5));
        Assert.That(CombatRuleSet.Default.ActionUseCostRule.CalculateUseCost(instance, null, 10), Is.EqualTo(7));

        Object.DestroyImmediate(action);
    }

    /// <summary>
    /// 행동 예정 단계가 현재 피로도를 유지하며 계획 목록을 갱신하는지 확인합니다.
    /// </summary>
    [Test]
    public void EquipAction_AddsPlanWithoutSpendingFatigue()
    {
        GameObject unitObject = new GameObject("plan-unit");
        Unit unit = unitObject.AddComponent<Unit>();
        unit.currentFatigue = 0;
        Action action = ScriptableObject.CreateInstance<Action>();
        action.type = ActionType.Attack;
        action.cost = 99;
        action.value = 1;

        bool equipped = unit.EquipAction(new DeckAction(action));

        Assert.That(equipped, Is.True);
        Assert.That(unit.currentFatigue, Is.EqualTo(0));
        Assert.That(unit.plannedAttackActions, Has.Count.EqualTo(1));

        Object.DestroyImmediate(action);
        Object.DestroyImmediate(unitObject);
    }

    /// <summary>
    /// 예정 피로도 소모량이 실제 사용 순서에 따른 초과 행동 부담을 포함하는지 확인합니다.
    /// </summary>
    [Test]
    public void PlannedFatigueCost_IncludesEscalatingUseCostRule()
    {
        GameObject unitObject = new GameObject("planned-cost-unit");
        Unit unit = unitObject.AddComponent<Unit>();
        Action action = ScriptableObject.CreateInstance<Action>();
        action.type = ActionType.Attack;
        action.cost = 1;
        action.value = 1;

        for (int i = 0; i < 8; i++)
            unit.EquipAction(new DeckAction(action));

        Assert.That(unit.plannedFatigueCost, Is.EqualTo(10));

        Object.DestroyImmediate(action);
        Object.DestroyImmediate(unitObject);
    }
}
