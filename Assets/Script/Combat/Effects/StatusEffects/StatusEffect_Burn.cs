using UnityEngine;

public class StatusEffect_Burn : StatusEffect
{
    public override string effectName => "Burn";

    public StatusEffect_Burn(int initialStacks) : base(initialStacks) { }

    public override void OnTurnEnd(Unit target)
    {
        if (stacks <= 0 || target == null || target.isDead)
            return;

        Debug.Log($"[StatusEffect_Burn] {target.unitName} takes {stacks} burn damage.");
        target.TakeDamage(stacks);
        target.statusEffects.RemoveEffect(GetType(), 1);
    }
}
