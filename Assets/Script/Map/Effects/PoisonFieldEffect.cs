using UnityEngine;

[CreateAssetMenu(fileName = "PoisonFieldEffect", menuName = "ScriptableObjects/Combat Effects/Map/Poison Field")]
public class PoisonFieldEffect : MapSpecialEffect
{
    [SerializeField] private CombatEffectTargetScope targetScope = CombatEffectTargetScope.AllUnits;
    [SerializeField] private int poisonStacksPerTurn = 1;

    public override void OnTurnStarted(MapEffectRuntimeContext context, Unit activeUnit)
    {
        if (activeUnit == null || activeUnit.isDead || poisonStacksPerTurn <= 0)
            return;

        if (!context.Manager.IsUnitInScope(activeUnit, targetScope))
            return;

        Debug.Log($"[PoisonFieldEffect] Applying poison to [{activeUnit.unitName}]");
        activeUnit.statusEffects?.AddEffect(new StatusEffect_Poison(poisonStacksPerTurn));
    }
}
