using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New TestEffect01", menuName = "ScriptableObjects/Effects/TestEffect01")]
public class TestEffect01 : ActionEffect
{
    public int directDamage = 10;

    public override void ApplyEffect(ActionInstance selfInstance, Unit owner, int myIndex)
    {
        // 행동 주체의 반대 진영 유닛(타겟)을 찾습니다.
        Unit target = GetFirstAliveEnemy(owner);
        if (target != null)
        {
            Debug.Log($"[Effect 발동!] {selfInstance.baseAction.name}의 효과로 {target.unitName}에게 {directDamage}의 직접 피해를 줍니다!");
            target.TakeDamage(directDamage);
        }
    }

    private Unit GetFirstAliveEnemy(Unit owner)
    {
        if (BattleManager.Instance == null) return null;

        List<Unit> targetList = owner.unitType == Unit.UnitType.Ally ? BattleManager.Instance.field.enemies : BattleManager.Instance.field.allies;
        foreach (Unit u in targetList)
        {
            if (!u.isDead) return u;
        }
        return null;
    }
}
