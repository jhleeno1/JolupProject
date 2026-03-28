using UnityEngine;

public abstract class MapSpecialEffect : CombatSpecialEffect
{
    public virtual void OnRegistered(MapEffectRuntimeContext context) { }
    public virtual void OnUnregistered(MapEffectRuntimeContext context) { }
    public virtual void OnBattleStarted(MapEffectRuntimeContext context) { }
    public virtual void OnTurnStarted(MapEffectRuntimeContext context, Unit activeUnit) { }
    public virtual void OnTurnEnded(MapEffectRuntimeContext context, Unit activeUnit) { }
    public virtual void OnActionExecuted(MapEffectRuntimeContext context, Unit attacker, Unit target, ActionInstance action) { }
}
