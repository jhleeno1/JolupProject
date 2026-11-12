using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 정해 둔 순서대로 행동을 계획하는 행동 패턴입니다. (튜토리얼처럼 결과를 예측할 수 있어야 하는 전투용)
///
/// - 공격 계획: attackTurns[0] 은 이 유닛의 첫 번째 공격 턴, [1] 은 두 번째 공격 턴 ... 에 그대로 넣습니다.
/// - 방어 계획: defenseTurns 도 같은 방식으로, 이 유닛이 공격받는 턴마다 차례로 씁니다.
/// - 정해 둔 턴이 끝나면 일반 적처럼 무작위로 채웁니다.
/// 피로도와 상관없이 정해 둔 행동을 반드시 넣고 싶으면 ignoreFatigue 를 켭니다.
/// </summary>
[CreateAssetMenu(fileName = "UnitActionPattern_Scripted", menuName = "ScriptableObjects/Unit Action Pattern/Scripted")]
public class UnitActionPattern_Scripted : UnitActionPatternBase
{
    [System.Serializable]
    public class TurnPlan
    {
        public List<Action> actions = new List<Action>();
    }

    [Tooltip("공격 턴마다 순서대로 넣을 공격 행동입니다.")]
    [SerializeField] private List<TurnPlan> attackTurns = new List<TurnPlan>();

    [Tooltip("공격받는 턴마다 순서대로 넣을 방어 행동입니다.")]
    [SerializeField] private List<TurnPlan> defenseTurns = new List<TurnPlan>();

    [Tooltip("켜면 피로도가 모자라도 정해 둔 행동을 그대로 넣습니다.")]
    [SerializeField] private bool ignoreFatigue = true;

    private int attackTurnIndex;
    private int defenseTurnIndex;

    public override void Initialize(Unit unit)
    {
        base.Initialize(unit);
        attackTurnIndex = 0;
        defenseTurnIndex = 0;
    }

    public override void PlanAttackActions(Unit unit)
    {
        if (unit == null)
            return;

        TurnPlan plan = attackTurnIndex < attackTurns.Count ? attackTurns[attackTurnIndex] : null;
        attackTurnIndex++;

        if (plan == null)
        {
            unit.FillRandomAttackActions();
            return;
        }

        unit.plannedAttackActions.Clear();
        ApplyPlan(unit, plan);
    }

    public override void PlanDefenseActions(Unit unit)
    {
        if (unit == null)
            return;

        TurnPlan plan = defenseTurnIndex < defenseTurns.Count ? defenseTurns[defenseTurnIndex] : null;
        defenseTurnIndex++;

        if (plan == null)
        {
            unit.FillRandomDefenseActions();
            return;
        }

        unit.plannedDefenseActions.Clear();
        ApplyPlan(unit, plan);
    }

    private void ApplyPlan(Unit unit, TurnPlan plan)
    {
        if (ignoreFatigue)
        {
            foreach (Action action in plan.actions)
                ForceAddAction(unit, action);
        }
        else
        {
            TryEquipActionsInOrder(unit, plan.actions);
        }
    }
}
