using System.Collections.Generic;

/// <summary>
/// 전투 행동 계획을 변경하거나 실행할 수 있는지 판단하는 규칙 인터페이스입니다.
/// 외부 시스템이 전투 입력 흐름에 일관된 검증 기준을 제공할 수 있도록 합니다.
/// </summary>
public interface IActionSelectionRule
{
    /// <summary>
    /// 유닛의 행동 계획에 행동을 추가할 수 있는지 판단합니다.
    /// </summary>
    bool CanEquipAction(Unit unit, DeckAction action);

    /// <summary>
    /// 유닛의 행동 계획에서 행동을 제거할 수 있는지 판단합니다.
    /// </summary>
    bool CanUnequipAction(Unit unit, ActionInstance actionInstance);

    /// <summary>
    /// 현재 플레이어 행동 계획을 실행 확정할 수 있는지 판단합니다.
    /// </summary>
    bool CanConfirmPlayerAction(Unit playerUnit, Unit enemyUnit, bool isAttackTurn);

    /// <summary>
    /// 유닛의 행동 계획에 행동이 추가된 직후 호출됩니다.
    /// </summary>
    void OnActionEquipped(Unit unit, ActionInstance actionInstance);
}

/// <summary>
/// 전투 행동 선택과 실행 확정에 적용되는 공용 정책 계층입니다.
/// 등록된 규칙을 순서대로 평가하여 전투 입력의 승인 여부를 결정합니다.
/// </summary>
public static class ActionSelectionPolicy
{
    private static readonly List<IActionSelectionRule> Rules = new List<IActionSelectionRule>();

    /// <summary>
    /// 공용 행동 정책 목록에 규칙을 등록합니다.
    /// </summary>
    public static void Register(IActionSelectionRule rule)
    {
        if (rule == null || Rules.Contains(rule))
            return;

        Rules.Add(rule);
    }

    /// <summary>
    /// 공용 행동 정책 목록에서 규칙을 해제합니다.
    /// </summary>
    public static void Unregister(IActionSelectionRule rule)
    {
        if (rule == null)
            return;

        Rules.Remove(rule);
    }

    /// <summary>
    /// 등록된 규칙을 평가하여 행동 추가 가능 여부를 반환합니다.
    /// </summary>
    public static bool CanEquipAction(Unit unit, DeckAction action)
    {
        foreach (IActionSelectionRule rule in Rules)
        {
            if (!rule.CanEquipAction(unit, action))
                return false;
        }

        return true;
    }

    /// <summary>
    /// 등록된 규칙을 평가하여 행동 제거 가능 여부를 반환합니다.
    /// </summary>
    public static bool CanUnequipAction(Unit unit, ActionInstance actionInstance)
    {
        foreach (IActionSelectionRule rule in Rules)
        {
            if (!rule.CanUnequipAction(unit, actionInstance))
                return false;
        }

        return true;
    }

    /// <summary>
    /// 등록된 규칙을 평가하여 현재 플레이어 계획의 실행 확정 가능 여부를 반환합니다.
    /// </summary>
    public static bool CanConfirmPlayerAction(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        foreach (IActionSelectionRule rule in Rules)
        {
            if (!rule.CanConfirmPlayerAction(playerUnit, enemyUnit, isAttackTurn))
                return false;
        }

        return true;
    }

    /// <summary>
    /// 테스트 격리와 런타임 정리를 위해 모든 규칙을 비웁니다.
    /// </summary>
    /// <summary>
    /// 행동이 계획 목록에 추가된 직후 등록된 규칙에 알립니다.
    /// </summary>
    public static void NotifyActionEquipped(Unit unit, ActionInstance actionInstance)
    {
        foreach (IActionSelectionRule rule in Rules)
            rule.OnActionEquipped(unit, actionInstance);
    }

    public static void Clear()
    {
        Rules.Clear();
    }
}
