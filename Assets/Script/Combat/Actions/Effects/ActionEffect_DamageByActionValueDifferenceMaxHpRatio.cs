using UnityEngine;

/// <summary>
/// 자기 행동값과 상대 행동값의 차이에 따라 상대 최대 체력 비례 피해를 적용하는 행동 효과입니다.
/// 합을 대는 상대 행동이 없는 상황에서는 설정에 따라 즉사 효과를 적용합니다.
/// </summary>
[CreateAssetMenu(fileName = "New DamageByActionValueDifferenceMaxHpRatio", menuName = "ScriptableObjects/Effects/DamageByActionValueDifferenceMaxHpRatio")]
public class ActionEffect_DamageByActionValueDifferenceMaxHpRatio : ActionEffect
{
    /// <summary>
    /// 행동값 차이 1당 상대 최대 체력에 곱할 피해 비율입니다.
    /// </summary>
    public float maxHpRatioPerDifference = 0.1f;

    /// <summary>
    /// 합을 대는 상대 행동이 없을 때 상대를 즉시 처치할지 결정합니다.
    /// </summary>
    public bool killOpponentWhenNoOpposingAction = true;

    /// <summary>
    /// 행동값 차이를 계산해 상대에게 최대 체력 비례 피해를 적용합니다.
    /// </summary>
    /// <param name="context">효과 처리에 필요한 전투 문맥입니다.</param>
    public override void ApplyEffect(ActionEffectContext context)
    {
        if (context == null || context.opponent == null || context.selfAction == null)
            return;

        if (context.opposingAction == null)
        {
            KillOpponentWithoutOpposingAction(context);
            return;
        }

        int valueDifference = Mathf.Abs(context.opposingAction.currentValue - context.selfAction.currentValue);
        int damage = Mathf.RoundToInt(context.opponent.maxHp * maxHpRatioPerDifference * valueDifference);
        if (damage <= 0)
            return;

        context.opponent.TakeDamage(damage);

        AddDamageVisualEvent(context, damage);
        Debug.Log($"[{name}] {context.opponent.unitName}에게 행동값 차이 {valueDifference}에 따른 피해 {damage}를 적용했습니다.");
    }

    /// <summary>
    /// 효과 피해 결과를 전투 비주얼 이벤트 목록에 기록합니다.
    /// </summary>
    /// <param name="context">효과 처리에 필요한 전투 문맥입니다.</param>
    /// <param name="damage">적용된 피해량입니다.</param>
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

        ApplySnapshot(context, evt);
        context.turnResult.events.Add(evt);
    }

    /// <summary>
    /// 합을 대는 상대 행동이 없는 경우 설정에 따라 상대를 즉시 처치합니다.
    /// </summary>
    /// <param name="context">효과 처리에 필요한 전투 문맥입니다.</param>
    private void KillOpponentWithoutOpposingAction(ActionEffectContext context)
    {
        if (!killOpponentWhenNoOpposingAction || context.opponent == null || context.opponent.isDead)
            return;

        int remainingHp = context.opponent.currentHp;
        context.opponent.currentHp = 0;
        context.opponent.CheckDeath();

        AddInstantKillVisualEvent(context, remainingHp);
        Debug.Log($"[{name}] {context.opponent.unitName}에게 합을 대는 행동이 없어 즉사 효과를 적용했습니다.");
    }

    /// <summary>
    /// 즉사 결과를 전투 비주얼 이벤트 목록에 기록합니다.
    /// </summary>
    /// <param name="context">효과 처리에 필요한 전투 문맥입니다.</param>
    /// <param name="damage">즉사 처리 직전에 남아 있던 체력입니다.</param>
    private void AddInstantKillVisualEvent(ActionEffectContext context, int damage)
    {
        if (context.turnResult == null)
            return;

        VisualEvent evt = new VisualEvent(VisualEventType.DamageDealt, $"[{context.opponent.unitName}] is executed by an unmatched action.")
        {
            sourceUnit = context.owner,
            targetUnit = context.opponent,
            value = damage,
            actionInstance = context.selfAction
        };

        ApplySnapshot(context, evt);
        context.turnResult.events.Add(evt);
    }

    /// <summary>
    /// 효과 처리 직후의 양쪽 유닛 상태를 비주얼 이벤트에 기록합니다.
    /// </summary>
    /// <param name="context">효과 처리에 필요한 전투 문맥입니다.</param>
    /// <param name="evt">상태 스냅샷을 기록할 비주얼 이벤트입니다.</param>
    private void ApplySnapshot(ActionEffectContext context, VisualEvent evt)
    {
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
    }
}
