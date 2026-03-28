using UnityEngine;

[CreateAssetMenu(fileName = "BurnFieldEffect", menuName = "ScriptableObjects/Combat Effects/Map/Burn Field")]
public class BurnFieldEffect : MapSpecialEffect
{
    [SerializeField] private CombatEffectTargetScope targetScope = CombatEffectTargetScope.AllUnits;
    [SerializeField] private int burnStacksPerTurn = 1;

    public override void OnTurnStarted(MapEffectRuntimeContext context, Unit activeUnit)
    {
        if (activeUnit == null || activeUnit.isDead || burnStacksPerTurn <= 0)
            return;

        if (!context.Manager.IsUnitInScope(activeUnit, targetScope))
            return;

        Debug.Log($"[BurnFieldEffect] Applying burn to [{activeUnit.unitName}]");
        activeUnit.statusEffects?.AddEffect(new StatusEffect_Burn(burnStacksPerTurn));
    }
}
