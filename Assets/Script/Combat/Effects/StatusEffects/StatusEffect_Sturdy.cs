using UnityEngine;

/// <summary>
/// 기본 공방 공격 피해를 현재 수치만큼 줄이는 상태이상입니다.
/// 전투 피해 문맥을 확인하여 조건에 맞는 피해량을 조정합니다.
/// </summary>
public class StatusEffect_Sturdy : StatusEffect
{
    /// <summary>전투 UI와 로그에 표시되는 상태이상 이름입니다.</summary>
    public override string effectName => "견고";

    /// <summary>
    /// 초기 수치를 지정하여 견고 상태이상을 생성합니다.
    /// </summary>
    public StatusEffect_Sturdy(int initialStacks) : base(initialStacks) { }

    /// <summary>
    /// 전투 문맥을 확인하여 기본 공방 공격 피해를 현재 수치만큼 감소시킵니다.
    /// </summary>
    public override void OnEffectTrigger(CombatEffectContext context)
    {
        if (context == null)
            return;

        if (context.timing != CombatEffectTiming.BeforeDamageApplied)
            return;

        if (context.damageSourceType != DamageSourceType.OpposedAction)
            return;

        if (context.sourceAction == null || context.sourceAction.baseAction == null)
            return;

        if (context.sourceAction.baseAction.type != ActionType.Attack)
            return;

        int reducedDamage = Mathf.Max(0, context.damageAmount - stacks);
        int blockedDamage = context.damageAmount - reducedDamage;
        context.damageAmount = reducedDamage;

        if (blockedDamage > 0 && context.targetUnit != null)
            Debug.Log($"[{effectName}] {context.targetUnit.unitName}이(가) 기본 공방 공격 피해를 {blockedDamage}만큼 줄였습니다.");
    }
}
