using UnityEngine;

public class StatusEffect_Poison : StatusEffect
{
    public override string effectName => "Poison";

    public StatusEffect_Poison(int initialStacks) : base(initialStacks) { }

    public override void OnTurnStart(Unit target)
    {
        if (stacks <= 0 || target == null || target.isDead)
            return;

        Debug.Log($"[StatusEffect_Poison] {target.unitName} takes {stacks} poison damage.");
        target.TakeDamage(stacks);
        target.statusEffects.RemoveEffect(GetType(), 1);
    }
}
