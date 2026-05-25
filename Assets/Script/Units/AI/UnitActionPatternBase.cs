using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 자동으로 행동을 계획하는 유닛의 행동 계획을 정의하는 ScriptableObject 기반 클래스입니다.
/// 공격과 방어 행동을 계획하는 진입점과 행동 장착에 필요한 공통 기능을 제공합니다.
/// </summary>
public abstract class UnitActionPatternBase : ScriptableObject
{
    /// <summary>
    /// 이 패턴이 행동을 계획하는 대상 유닛입니다.
    /// </summary>
    protected Unit owner;

    /// <summary>
    /// 행동 패턴이 제어할 유닛을 등록합니다.
    /// </summary>
    /// <param name="unit">행동 계획의 대상이 되는 유닛입니다.</param>
    public virtual void Initialize(Unit unit)
    {
        owner = unit;
    }

    /// <summary>
    /// 유닛의 공격 턴에 사용할 공격 행동 목록을 계획합니다.
    /// </summary>
    /// <param name="unit">공격 행동을 계획할 유닛입니다.</param>
    public abstract void PlanAttackActions(Unit unit);

    /// <summary>
    /// 유닛이 방어 대상으로 지정되었을 때 사용할 방어 행동 목록을 계획합니다.
    /// </summary>
    /// <param name="unit">방어 행동을 계획할 유닛입니다.</param>
    public abstract void PlanDefenseActions(Unit unit);

    /// <summary>
    /// 지정한 행동 데이터를 유닛의 행동 목록에서 찾아 장착합니다.
    /// </summary>
    /// <param name="unit">행동을 장착할 유닛입니다.</param>
    /// <param name="actionData">장착할 행동 데이터입니다.</param>
    /// <returns>행동 장착에 성공하면 true를 반환합니다.</returns>
    protected bool TryEquipAction(Unit unit, Action actionData)
    {
        DeckAction deckAction = FindDeckAction(unit, actionData);
        if (deckAction == null)
            return false;

        return unit.EquipAction(deckAction);
    }

    /// <summary>
    /// 지정한 행동 데이터를 여러 번 장착합니다.
    /// </summary>
    /// <param name="unit">행동을 장착할 유닛입니다.</param>
    /// <param name="actionData">장착할 행동 데이터입니다.</param>
    /// <param name="count">장착을 시도할 횟수입니다.</param>
    /// <returns>성공적으로 장착된 행동 수를 반환합니다.</returns>
    protected int TryEquipActionRepeated(Unit unit, Action actionData, int count)
    {
        int equippedCount = 0;
        int repeatCount = Mathf.Max(0, count);

        for (int i = 0; i < repeatCount; i++)
        {
            if (!TryEquipAction(unit, actionData))
                break;

            equippedCount++;
        }

        return equippedCount;
    }

    /// <summary>
    /// 지정한 행동 목록을 순서대로 장착합니다.
    /// </summary>
    /// <param name="unit">행동을 장착할 유닛입니다.</param>
    /// <param name="actions">장착할 행동 데이터 목록입니다.</param>
    /// <returns>성공적으로 장착된 행동 수를 반환합니다.</returns>
    protected int TryEquipActionsInOrder(Unit unit, IReadOnlyList<Action> actions)
    {
        int equippedCount = 0;
        if (actions == null)
            return equippedCount;

        for (int i = 0; i < actions.Count; i++)
        {
            if (actions[i] == null)
                continue;

            if (!TryEquipAction(unit, actions[i]))
                break;

            equippedCount++;
        }

        return equippedCount;
    }

    /// <summary>
    /// 지정한 행동 데이터를 현재 계획 목록에 직접 추가합니다.
    /// </summary>
    /// <param name="unit">행동을 추가할 유닛입니다.</param>
    /// <param name="actionData">추가할 행동 데이터입니다.</param>
    /// <returns>생성된 행동 인스턴스를 반환합니다.</returns>
    protected ActionInstance ForceAddAction(Unit unit, Action actionData)
    {
        if (unit == null || actionData == null)
            return null;

        DeckAction deckAction = FindDeckAction(unit, actionData);
        if (deckAction == null)
            deckAction = new DeckAction(actionData);

        ActionInstance actionInstance = new ActionInstance(deckAction);
        actionInstance.currentValue += GetActionValueBonus(unit, actionData.type);

        if (actionData.type == ActionType.Attack)
        {
            unit.plannedAttackActions.Add(actionInstance);
            actionInstance.TriggerOnEquipped(unit, unit.plannedAttackActions.Count - 1);
        }
        else
        {
            unit.plannedDefenseActions.Add(actionInstance);
            actionInstance.TriggerOnEquipped(unit, unit.plannedDefenseActions.Count - 1);
        }

        return actionInstance;
    }

    /// <summary>
    /// 지정한 행동 데이터를 현재 계획 목록에 여러 번 직접 추가합니다.
    /// </summary>
    /// <param name="unit">행동을 추가할 유닛입니다.</param>
    /// <param name="actionData">추가할 행동 데이터입니다.</param>
    /// <param name="count">추가할 횟수입니다.</param>
    /// <returns>생성된 행동 인스턴스 수를 반환합니다.</returns>
    protected int ForceAddActionRepeated(Unit unit, Action actionData, int count)
    {
        int addedCount = 0;
        int repeatCount = Mathf.Max(0, count);

        for (int i = 0; i < repeatCount; i++)
        {
            if (ForceAddAction(unit, actionData) == null)
                break;

            addedCount++;
        }

        return addedCount;
    }

    /// <summary>
    /// 지정한 행동들을 제외한 공격 행동 중에서 피로도 한도에 맞게 무작위 행동을 장착합니다.
    /// </summary>
    /// <param name="unit">공격 행동을 장착할 유닛입니다.</param>
    /// <param name="excludedActions">무작위 선택 후보에서 제외할 행동 데이터 목록입니다.</param>
    /// <returns>성공적으로 장착된 행동 수를 반환합니다.</returns>
    protected int EquipRandomAttackActionsExcept(Unit unit, IReadOnlyList<Action> excludedActions)
    {
        int equippedCount = 0;
        if (unit == null || unit.attackActions == null || unit.attackActions.Count == 0)
            return equippedCount;

        while (true)
        {
            List<DeckAction> candidates = GetEquippableAttackCandidates(unit, excludedActions);
            if (candidates.Count == 0)
                break;

            DeckAction selectedAction = candidates[Random.Range(0, candidates.Count)];
            if (!unit.EquipAction(selectedAction))
                break;

            equippedCount++;
        }

        return equippedCount;
    }

    /// <summary>
    /// 지정한 행동들을 제외하고 현재 피로도 계획에 추가 가능한 공격 후보 목록을 반환합니다.
    /// </summary>
    /// <param name="unit">공격 후보를 검색할 유닛입니다.</param>
    /// <param name="excludedActions">후보에서 제외할 행동 데이터 목록입니다.</param>
    /// <returns>장착 후보로 사용할 공격 행동 목록을 반환합니다.</returns>
    private List<DeckAction> GetEquippableAttackCandidates(Unit unit, IReadOnlyList<Action> excludedActions)
    {
        List<DeckAction> candidates = new List<DeckAction>();

        for (int i = 0; i < unit.attackActions.Count; i++)
        {
            DeckAction deckAction = unit.attackActions[i];
            if (deckAction == null || IsActionExcluded(deckAction.baseAction, excludedActions))
                continue;

            if (CanAffordProjectedAction(unit, deckAction))
                candidates.Add(deckAction);
        }

        return candidates;
    }

    /// <summary>
    /// 지정한 공격 행동을 추가했을 때 현재 피로도 안에서 실행 계획을 유지할 수 있는지 판단합니다.
    /// </summary>
    /// <param name="unit">피로도 계획을 검사할 유닛입니다.</param>
    /// <param name="deckAction">추가 후보인 공격 행동입니다.</param>
    /// <returns>현재 피로도 안에서 장착 가능한 후보이면 true를 반환합니다.</returns>
    private bool CanAffordProjectedAction(Unit unit, DeckAction deckAction)
    {
        if (unit == null || deckAction == null)
            return false;

        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        ActionInstance projectedAction = new ActionInstance(deckAction);
        int useIndex = unit.plannedAttackActions.Count + 1;
        int projectedCost = unit.plannedFatigueCost + rules.ActionUseCostRule.CalculateUseCost(projectedAction, unit, useIndex);

        return projectedCost <= unit.currentFatigue;
    }

    /// <summary>
    /// 지정한 행동 데이터가 제외 목록에 포함되어 있는지 확인합니다.
    /// </summary>
    /// <param name="actionData">검사할 행동 데이터입니다.</param>
    /// <param name="excludedActions">제외할 행동 데이터 목록입니다.</param>
    /// <returns>제외 목록에 포함된 행동이면 true를 반환합니다.</returns>
    private bool IsActionExcluded(Action actionData, IReadOnlyList<Action> excludedActions)
    {
        if (actionData == null || excludedActions == null)
            return false;

        for (int i = 0; i < excludedActions.Count; i++)
        {
            if (excludedActions[i] == actionData)
                return true;
        }

        return false;
    }

    /// <summary>
    /// 유닛의 행동 목록에서 지정한 행동 데이터와 연결된 덱 행동을 찾습니다.
    /// </summary>
    /// <param name="unit">행동 목록을 검색할 유닛입니다.</param>
    /// <param name="actionData">찾을 행동 데이터입니다.</param>
    /// <returns>행동 데이터와 연결된 덱 행동을 반환합니다.</returns>
    protected DeckAction FindDeckAction(Unit unit, Action actionData)
    {
        if (unit == null || actionData == null)
            return null;

        List<DeckAction> deckActions = actionData.type == ActionType.Attack
            ? unit.attackActions
            : unit.defenseActions;

        if (deckActions == null)
            return null;

        for (int i = 0; i < deckActions.Count; i++)
        {
            DeckAction deckAction = deckActions[i];
            if (deckAction != null && deckAction.baseAction == actionData)
                return deckAction;
        }

        return null;
    }

    /// <summary>
    /// 유닛의 현재 보정치를 행동 타입에 맞게 반환합니다.
    /// </summary>
    /// <param name="unit">보정치를 읽을 유닛입니다.</param>
    /// <param name="actionType">보정치를 적용할 행동 타입입니다.</param>
    /// <returns>행동 타입에 대응하는 전투값 보정치를 반환합니다.</returns>
    private int GetActionValueBonus(Unit unit, ActionType actionType)
    {
        if (unit == null)
            return 0;

        return actionType == ActionType.Attack
            ? unit.attackPowerBonus
            : unit.defensePowerBonus;
    }
}
