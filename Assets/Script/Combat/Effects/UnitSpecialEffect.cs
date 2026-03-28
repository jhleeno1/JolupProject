using UnityEngine;

public abstract class UnitSpecialEffect : CombatSpecialEffect
{
    public virtual void OnRegistered(UnitEffectRuntimeContext context) { }
    public virtual void OnUnregistered(UnitEffectRuntimeContext context) { }
    public virtual void OnBattleStarted(UnitEffectRuntimeContext context) { }
    public virtual void OnTurnStarted(UnitEffectRuntimeContext context) { }
    public virtual void OnTurnEnded(UnitEffectRuntimeContext context) { }
    public virtual void OnActionExecuted(UnitEffectRuntimeContext context, Unit target, ActionInstance action) { }
}
