using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 공방 결과에 따라 상대가 이후 사용할 마지막 행동 값을 조정하는 액션 이펙트입니다.
/// 상대 행동 값과 자기 행동 값을 비교하여 대상 행동의 값을 증감합니다.
/// </summary>
[CreateAssetMenu(fileName = "New AdjustOpponentLastActionValueByClashResult", menuName = "ScriptableObjects/Effects/AdjustOpponentLastActionValueByClashResult")]
public class ActionEffect_AdjustOpponentLastActionValueByClashResult : ActionEffect
{
    /// <summary>상대 행동이 더 낮은 값으로 공방에 참여했을 때 적용할 변화량입니다.</summary>
    public int opponentLostValueDelta = -1;

    /// <summary>상대 행동이 더 높은 값으로 공방에 참여했을 때 적용할 변화량입니다.</summary>
    public int opponentWonValueDelta = 1;

    /// <summary>
    /// 공방 결과 문맥을 읽어 상대의 마지막 예정 행동 값을 조정합니다.
    /// </summary>
    public override void ApplyEffect(ActionEffectContext context)
    {
        if (context == null || context.opponent == null || context.selfAction == null || context.opposingAction == null)
            return;

        if (context.timing != TriggerTiming.AfterOpposedAction)
            return;

        int valueDelta = 0;
        if (context.opposingAction.currentValue < context.selfAction.currentValue)
            valueDelta = opponentLostValueDelta;
        else if (context.opposingAction.currentValue > context.selfAction.currentValue)
            valueDelta = opponentWonValueDelta;

        if (valueDelta == 0)
            return;

        ActionInstance targetAction = FindLastPendingAction(context.opponent, context.opposingAction);
        if (targetAction == null)
            return;

        targetAction.currentValue += valueDelta;
        Debug.Log($"[{name}] {context.opponent.unitName}의 마지막 예정 행동 값이 {valueDelta}만큼 변화했습니다. 현재 값: {targetAction.currentValue}");
    }

    /// <summary>
    /// 상대 행동과 같은 종류의 예정 행동 중 실행 순서가 가장 뒤에 있는 행동을 찾습니다.
    /// </summary>
    private ActionInstance FindLastPendingAction(Unit opponent, ActionInstance opposingAction)
    {
        if (opponent == null || opposingAction == null || opposingAction.baseAction == null)
            return null;

        List<ActionInstance> plannedActions = opposingAction.baseAction.type == ActionType.Attack
            ? opponent.plannedAttackActions
            : opponent.plannedDefenseActions;

        for (int i = plannedActions.Count - 1; i >= 0; i--)
        {
            ActionInstance action = plannedActions[i];
            if (action != null && action.isExecuted == false)
                return action;
        }

        return null;
    }
}
