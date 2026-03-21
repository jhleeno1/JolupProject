using UnityEngine;

public class Unit_Enemy : Unit
{
    private void Awake()
    {
        unitType = UnitType.Enemy;
    }

    protected override void HandleTurnStarted(Unit unit)
    {
        base.HandleTurnStarted(unit);
        
        // 적군 턴 시작 시 자동으로 공격 행동 랜덤 장착
        if (unit == this)
        {
            FillRandomAttackActions();
        }
    }

    protected override void HandleTargetSelected(Unit target)
    {
        base.HandleTargetSelected(target);
        
        // 타겟이 되었을 때(수비 시) 자동으로 수비 행동 랜덤 장착
        if (target == this)
        {
            FillRandomDefenseActions();
        }
    }
}