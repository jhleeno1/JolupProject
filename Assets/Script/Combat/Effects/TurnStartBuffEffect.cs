using UnityEngine;

[CreateAssetMenu(fileName = "TurnStartBuffEffect", menuName = "ScriptableObjects/Combat Effects/Unit/Turn Start Buff")]
public class TurnStartBuffEffect : UnitSpecialEffect
{
    [SerializeField] private int shieldPerTurn = 2;

    public override void OnTurnStarted(UnitEffectRuntimeContext context)
    {
        if (context.Owner == null || context.Owner.isDead || shieldPerTurn <= 0)
            return;

        Debug.Log($"[TurnStartBuffEffect] [{context.Owner.unitName}] gains {shieldPerTurn} shield.");
        context.Owner.AddShield(shieldPerTurn);
    }
}
