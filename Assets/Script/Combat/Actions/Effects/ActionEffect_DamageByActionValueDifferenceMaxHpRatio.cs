using UnityEngine;

/// <summary>
/// 자기 행동 값과 상대 행동 값의 차이에 따라 상대 최대 체력 비례 피해를 주는 액션 이펙트입니다.
/// 피해는 액션 이펙트 원인으로 기록되어 피해 반응 효과가 원인을 구분할 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "New DamageByActionValueDifferenceMaxHpRatio", menuName = "ScriptableObjects/Effects/DamageByActionValueDifferenceMaxHpRatio")]
public class ActionEffect_DamageByActionValueDifferenceMaxHpRatio : ActionEffect
{
    /// <summary>행동 값 차이 1당 상대 최대 체력에 곱할 비율입니다.</summary>
    public float maxHpRatioPerDifference = 0.1f;

    /// <summary>
    /// 공방 문맥의 행동 값 차이를 계산하여 상대에게 최대 체력 비례 피해를 적용합니다.
    /// </summary>
    public override void ApplyEffect(ActionEffectContext context)
    {
        if (context == null || context.opponent == null || context.selfAction == null || context.opposingAction == null)
            return;

        int valueDifference = Mathf.Abs(context.opposingAction.currentValue - context.selfAction.currentValue);
        int damage = Mathf.RoundToInt(context.opponent.maxHp * maxHpRatioPerDifference * valueDifference);
        if (damage <= 0)
            return;

        context.opponent.TakeDamage(damage);

        AddDamageVisualEvent(context, damage);
        Debug.Log($"[{name}] {context.opponent.unitName}에게 행동 값 차이 {valueDifference}에 따른 피해 {damage}을 적용했습니다.");
    }

    /// <summary>
    /// 액션 이펙트 피해 결과를 전투 비주얼 이벤트 목록에 기록합니다.
    /// </summary>
    private void AddDamageVisualEvent(ActionEffectContext context, int damage)
    {
        if (context.turnResult == null)
            return;

        VisualEvent evt = new VisualEvent(VisualEventType.DamageDealt, $"[{context.opponent.unitName}] takes {damage} effect damage.")
        {
            sourceUnit = context.owner,
            targetUnit = context.opponent,
            value = damage,
            actionInstance = context.selfAction
        };

        if (context.owner != null)
        {
            evt.sourceHp = context.owner.currentHp;
            evt.sourceFatigue = context.owner.currentFatigue;
            evt.sourceFlow = context.owner.currentFlow;
            evt.sourceShield = context.owner.currentShield;
        }

        if (context.opponent != null)
        {
            evt.targetHp = context.opponent.currentHp;
            evt.targetFatigue = context.opponent.currentFatigue;
            evt.targetFlow = context.opponent.currentFlow;
            evt.targetShield = context.opponent.currentShield;
        }

        context.turnResult.events.Add(evt);
    }
}
