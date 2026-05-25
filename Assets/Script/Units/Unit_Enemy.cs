using UnityEngine;

/// <summary>
/// 전투에서 적 진영으로 동작하는 유닛입니다.
/// 행동 패턴 컴포넌트를 통해 공격과 방어 행동 계획을 위임하며, 기본 행동 계획을 함께 제공합니다.
/// </summary>
public class Unit_Enemy : Unit
{
    /// <summary>
    /// 이 적 유닛의 공격과 방어 행동을 계획하는 패턴 인스턴스입니다.
    /// </summary>
    private UnitActionPatternBase unitActionPattern;

    /// <summary>
    /// 유닛 데이터에서 복제한 행동 패턴 인스턴스입니다.
    /// </summary>
    private UnitActionPatternBase spawnedActionPattern;

    /// <summary>
    /// 유닛 생성 시 적 타입을 설정합니다.
    /// </summary>
    private void Awake()
    {
        unitType = UnitType.Enemy;
    }

    /// <summary>
    /// 유닛 초기화 이후 행동 패턴이 현재 유닛을 참조하도록 연결합니다.
    /// </summary>
    /// <param name="data">유닛의 기본 능력치와 행동 목록을 담은 데이터입니다.</param>
    public override void Init(UnitData data)
    {
        base.Init(data);
        InitializeActionPattern();
    }

    /// <summary>
    /// 공격 턴이 시작되었을 때 행동 패턴을 통해 공격 행동을 계획합니다.
    /// </summary>
    /// <param name="unit">현재 턴을 시작한 유닛입니다.</param>
    protected override void HandleTurnStarted(Unit unit)
    {
        base.HandleTurnStarted(unit);

        if (unit == this)
        {
            if (unitActionPattern != null)
                unitActionPattern.PlanAttackActions(this);
            else
                FillRandomAttackActions();
        }
    }

    /// <summary>
    /// 방어 대상으로 지정되었을 때 행동 패턴을 통해 방어 행동을 계획합니다.
    /// </summary>
    /// <param name="target">이번 공격의 방어 대상으로 지정된 유닛입니다.</param>
    protected override void HandleTargetSelected(Unit target)
    {
        base.HandleTargetSelected(target);

        if (target == this)
        {
            if (unitActionPattern != null)
                unitActionPattern.PlanDefenseActions(this);
            else
                FillRandomDefenseActions();
        }
    }

    /// <summary>
    /// 유닛 데이터에 연결된 행동 패턴 에셋을 복제하고 대상 유닛을 등록합니다.
    /// </summary>
    private void InitializeActionPattern()
    {
        if (spawnedActionPattern == null && unitData != null && unitData.actionPattern != null)
        {
            spawnedActionPattern = Instantiate(unitData.actionPattern);
            unitActionPattern = spawnedActionPattern;
        }

        if (unitActionPattern != null)
            unitActionPattern.Initialize(this);
    }
}
