using System.Collections.Generic;
using UnityEngine;

public class CombatEffectManager : Singleton<CombatEffectManager>
{
    private readonly List<MapEffectRuntimeContext> activeMapEffects = new List<MapEffectRuntimeContext>();
    private readonly Dictionary<Unit, List<UnitEffectRuntimeContext>> activeUnitEffects = new Dictionary<Unit, List<UnitEffectRuntimeContext>>();

    private StageNodeRuntimeData currentNodeData;
    private bool isSubscribed;

    protected override void Awake()
    {
        base.Awake();
        SubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        ClearMapEffects();
        ClearUnitEffects();
    }

    private void SubscribeEvents()
    {
        if (isSubscribed)
            return;

        isSubscribed = true;

        if (MapManager.Instance != null)
            MapManager.Instance.OnStageNodeEntered += HandleStageNodeEntered;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStarted += HandleBattleStarted;
            BattleManager.Instance.OnTurnStarted += HandleTurnStarted;
            BattleManager.Instance.OnTurnEnded += HandleTurnEnded;
            BattleManager.Instance.OnActionExecuted += HandleActionExecuted;
            BattleManager.Instance.OnUnitDied += HandleUnitDied;
            BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed)
            return;

        isSubscribed = false;

        if (MapManager.Instance != null)
            MapManager.Instance.OnStageNodeEntered -= HandleStageNodeEntered;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStarted -= HandleBattleStarted;
            BattleManager.Instance.OnTurnStarted -= HandleTurnStarted;
            BattleManager.Instance.OnTurnEnded -= HandleTurnEnded;
            BattleManager.Instance.OnActionExecuted -= HandleActionExecuted;
            BattleManager.Instance.OnUnitDied -= HandleUnitDied;
            BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
        }
    }

    public void RegisterUnitEffects(Unit owner, IEnumerable<UnitSpecialEffect> effects)
    {
        if (owner == null)
            return;

        UnregisterUnitEffects(owner);

        if (effects == null)
            return;

        List<UnitEffectRuntimeContext> contexts = new List<UnitEffectRuntimeContext>();
        foreach (UnitSpecialEffect effect in effects)
        {
            if (effect == null)
                continue;

            UnitEffectRuntimeContext context = new UnitEffectRuntimeContext(this, effect, owner);
            contexts.Add(context);
            effect.OnRegistered(context);
            Debug.Log($"[CombatEffectManager] Registered unit effect [{effect.EffectName}] for [{owner.unitName}]");
        }

        if (contexts.Count > 0)
            activeUnitEffects[owner] = contexts;
    }

    public void UnregisterUnitEffects(Unit owner)
    {
        if (owner == null || !activeUnitEffects.TryGetValue(owner, out List<UnitEffectRuntimeContext> contexts))
            return;

        foreach (UnitEffectRuntimeContext context in contexts)
        {
            context.Effect.OnUnregistered(context);
            Debug.Log($"[CombatEffectManager] Unregistered unit effect [{context.Effect.EffectName}] for [{owner.unitName}]");
        }

        activeUnitEffects.Remove(owner);
    }

    public bool IsUnitInScope(Unit owner, CombatEffectTargetScope scope)
    {
        if (owner == null)
            return false;

        switch (scope)
        {
            case CombatEffectTargetScope.AlliesOnly:
                return owner.unitType == Unit.UnitType.Ally;
            case CombatEffectTargetScope.EnemiesOnly:
                return owner.unitType == Unit.UnitType.Enemy;
            default:
                return true;
        }
    }

    private void HandleStageNodeEntered(StageNodeRuntimeData nodeData)
    {
        currentNodeData = nodeData;
        RefreshMapEffects(nodeData);
    }

    private void HandleBattleStarted()
    {
        if (currentNodeData == null && StageManager.Instance != null)
            currentNodeData = StageManager.Instance.CurrentNodeData;

        Debug.Log("[CombatEffectManager] Battle started. Refreshing registered map/unit effects.");
        RefreshMapEffects(currentNodeData);
        RefreshUnitEffectsFromBattlefield();

        foreach (MapEffectRuntimeContext context in activeMapEffects)
            context.Effect.OnBattleStarted(context);

        foreach (List<UnitEffectRuntimeContext> contexts in activeUnitEffects.Values)
        {
            foreach (UnitEffectRuntimeContext context in contexts)
                context.Effect.OnBattleStarted(context);
        }
    }

    private void HandleTurnStarted(Unit activeUnit)
    {
        Debug.Log($"[CombatEffectManager] Turn started for [{activeUnit.unitName}]");

        foreach (MapEffectRuntimeContext context in activeMapEffects)
            context.Effect.OnTurnStarted(context, activeUnit);

        if (activeUnit != null && activeUnitEffects.TryGetValue(activeUnit, out List<UnitEffectRuntimeContext> contexts))
        {
            foreach (UnitEffectRuntimeContext context in contexts)
            {
                context.MarkTriggered();
                context.Effect.OnTurnStarted(context);
            }
        }
    }

    private void HandleTurnEnded(Unit activeUnit)
    {
        foreach (MapEffectRuntimeContext context in activeMapEffects)
            context.Effect.OnTurnEnded(context, activeUnit);

        if (activeUnit != null && activeUnitEffects.TryGetValue(activeUnit, out List<UnitEffectRuntimeContext> contexts))
        {
            foreach (UnitEffectRuntimeContext context in contexts)
                context.Effect.OnTurnEnded(context);
        }
    }

    private void HandleActionExecuted(Unit attacker, Unit target, ActionInstance action)
    {
        foreach (MapEffectRuntimeContext context in activeMapEffects)
            context.Effect.OnActionExecuted(context, attacker, target, action);

        if (attacker != null && activeUnitEffects.TryGetValue(attacker, out List<UnitEffectRuntimeContext> contexts))
        {
            foreach (UnitEffectRuntimeContext context in contexts)
            {
                context.MarkTriggered();
                context.Effect.OnActionExecuted(context, target, action);
            }
        }
    }

    private void HandleUnitDied(Unit deadUnit)
    {
        UnregisterUnitEffects(deadUnit);
    }

    private void HandleBattleEnded(bool hasAlly, bool hasEnemy)
    {
        Debug.Log($"[CombatEffectManager] Battle ended. AllyAlive={hasAlly}, EnemyAlive={hasEnemy}");
    }

    private void RefreshMapEffects(StageNodeRuntimeData nodeData)
    {
        ClearMapEffects();

        if (nodeData == null || !(nodeData.Definition is BattleStageNodeDefinition battleNode) || battleNode.MapSpecialEffects == null)
            return;

        foreach (MapSpecialEffect effect in battleNode.MapSpecialEffects)
        {
            if (effect == null)
                continue;

            MapEffectRuntimeContext context = new MapEffectRuntimeContext(this, effect, nodeData);
            activeMapEffects.Add(context);
            effect.OnRegistered(context);
            Debug.Log($"[CombatEffectManager] Registered map effect [{effect.EffectName}] for node [{nodeData.DisplayName}]");
        }
    }

    private void RefreshUnitEffectsFromBattlefield()
    {
        ClearUnitEffects();

        BattleManager battleManager = BattleManager.Instance;
        if (battleManager == null || battleManager.field == null)
            return;

        RegisterUnitEffectList(battleManager.field.allies);
        RegisterUnitEffectList(battleManager.field.enemies);
    }

    private void RegisterUnitEffectList(List<Unit> units)
    {
        if (units == null)
            return;

        foreach (Unit unit in units)
        {
            if (unit == null || unit.unitData == null)
                continue;

            RegisterUnitEffects(unit, unit.unitData.specialEffects);
        }
    }

    private void ClearMapEffects()
    {
        foreach (MapEffectRuntimeContext context in activeMapEffects)
            context.Effect.OnUnregistered(context);

        activeMapEffects.Clear();
    }

    private void ClearUnitEffects()
    {
        List<Unit> owners = new List<Unit>(activeUnitEffects.Keys);
        foreach (Unit owner in owners)
            UnregisterUnitEffects(owner);
    }
}
