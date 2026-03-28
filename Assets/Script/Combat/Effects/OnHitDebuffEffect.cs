using UnityEngine;

[CreateAssetMenu(fileName = "OnHitDebuffEffect", menuName = "ScriptableObjects/Combat Effects/Unit/On Hit Debuff")]
public class OnHitDebuffEffect : UnitSpecialEffect
{
    [SerializeField] private int poisonStacksOnHit = 1;

    public override void OnActionExecuted(UnitEffectRuntimeContext context, Unit target, ActionInstance action)
    {
        if (context.Owner == null || context.Owner.isDead || target == null || target.isDead || poisonStacksOnHit <= 0)
            return;

        Debug.Log($"[OnHitDebuffEffect] [{context.Owner.unitName}] applies poison to [{target.unitName}]");
        target.statusEffects?.AddEffect(new StatusEffect_Poison(poisonStacksOnHit));
    }
}
