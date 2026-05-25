using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 질투 보스의 공격 행동 순서를 계획하는 전용 행동 패턴입니다.
/// 일반 공격 턴과 특수 공격 턴을 주기적으로 전환하며, 특수 공격 턴에는 기대 행동 이후 질투 행동을 배치합니다.
/// </summary>
[CreateAssetMenu(fileName = "UnitActionPattern_Jealousy", menuName = "ScriptableObjects/Unit Action Pattern/Jealousy")]
public class UnitActionPattern_Jealousy : UnitActionPatternBase
{
    /// <summary>
    /// 특수 공격 패턴이 실행되는 공격 턴 간격입니다.
    /// </summary>
    [SerializeField, Min(1)] private int specialPatternInterval = 3;

    /// <summary>
    /// 특수 공격 패턴에서 질투 행동 이전에 장착할 기대 행동의 개수입니다.
    /// </summary>
    [SerializeField, Min(0)] private int expectationCount = 2;

    /// <summary>
    /// 특수 공격 패턴에서 먼저 실행되는 기대 행동 데이터입니다.
    /// </summary>
    [SerializeField] private Action expectationAction;

    /// <summary>
    /// 특수 공격 패턴의 마지막에 실행되는 질투 행동 데이터입니다.
    /// </summary>
    [SerializeField] private Action jealousyAction;

    /// <summary>
    /// 다음 특수 공격 패턴까지 누적된 공격 계획 횟수입니다.
    /// </summary>
    private int attackPatternStep;

    /// <summary>
    /// 행동 패턴이 제어할 유닛을 등록하고 공격 계획 주기를 초기 상태로 맞춥니다.
    /// </summary>
    /// <param name="unit">행동 계획의 대상이 되는 보스 유닛입니다.</param>
    public override void Initialize(Unit unit)
    {
        base.Initialize(unit);
        attackPatternStep = 0;
    }

    /// <summary>
    /// 공격 행동을 계획하는 시점에만 주기를 갱신하고 현재 순서에 맞는 공격 행동을 계획합니다.
    /// </summary>
    /// <param name="unit">공격 행동을 계획할 보스 유닛입니다.</param>
    public override void PlanAttackActions(Unit unit)
    {
        if (unit == null)
            return;

        attackPatternStep++;

        if (ShouldUseSpecialPattern())
        {
            PlanSpecialAttackActions(unit);
            attackPatternStep = 0;
            return;
        }

        PlanNormalAttackActions(unit);
    }

    /// <summary>
    /// 방어 대상으로 지정되었을 때 사용할 방어 행동을 계획합니다.
    /// </summary>
    /// <param name="unit">방어 행동을 계획할 보스 유닛입니다.</param>
    public override void PlanDefenseActions(Unit unit)
    {
        if (unit == null)
            return;

        unit.FillRandomDefenseActions();
    }

    /// <summary>
    /// 현재 공격 계획 순서에서 특수 공격 패턴을 사용할지 판단합니다.
    /// </summary>
    /// <returns>특수 공격 패턴을 사용할 턴이면 true를 반환합니다.</returns>
    private bool ShouldUseSpecialPattern()
    {
        return specialPatternInterval > 0 && attackPatternStep >= specialPatternInterval;
    }

    /// <summary>
    /// 기대 행동을 지정 횟수만큼 배치한 뒤 질투 행동을 배치합니다.
    /// </summary>
    /// <param name="unit">특수 공격 행동을 장착할 보스 유닛입니다.</param>
    private void PlanSpecialAttackActions(Unit unit)
    {
        RecoverOpponentFatigueToMax(unit);
        unit.plannedAttackActions.Clear();
        ForceAddActionRepeated(unit, expectationAction, expectationCount);
        ForceAddAction(unit, jealousyAction);
    }

    /// <summary>
    /// 일반 공격 턴에 사용할 행동을 기본 공격 계획 방식으로 배치합니다.
    /// </summary>
    /// <param name="unit">일반 공격 행동을 장착할 보스 유닛입니다.</param>
    private void PlanNormalAttackActions(Unit unit)
    {
        EquipRandomAttackActionsExcept(unit, new[] { expectationAction, jealousyAction });
    }

    /// <summary>
    /// 특수 공격 패턴을 받을 상대 진영의 피로도를 최대치로 회복합니다.
    /// </summary>
    /// <param name="unit">특수 공격 패턴을 사용하는 보스 유닛입니다.</param>
    private void RecoverOpponentFatigueToMax(Unit unit)
    {
        if (unit == null || BattleManager.Instance == null || BattleManager.Instance.field == null)
            return;

        List<Unit> opponents = unit.unitType == Unit.UnitType.Enemy
            ? BattleManager.Instance.field.allies
            : BattleManager.Instance.field.enemies;

        if (opponents == null)
            return;

        for (int i = 0; i < opponents.Count; i++)
        {
            Unit opponent = opponents[i];
            if (opponent == null || opponent.isDead)
                continue;

            opponent.currentFatigue = opponent.maxFatigue;
            opponent.ClearTrackedFatigueSpent();
        }
    }
}
