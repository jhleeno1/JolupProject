using UnityEngine;

public class Unit_Player : Unit
{
    private void Awake()
    {
        unitType = UnitType.Ally;
    }

    protected override void HandleTurnStarted(Unit unit)
    {
        base.HandleTurnStarted(unit);
        // 플레이어는 UI를 통해 행동을 선택하므로 자동 장착 로직을 수행하지 않음
    }

    protected override void HandleTargetSelected(Unit target)
    {
        base.HandleTargetSelected(target);
        // 플레이어는 타겟이 되었을 때(수비 시) 자동 장착을 하지 않음
    }
}