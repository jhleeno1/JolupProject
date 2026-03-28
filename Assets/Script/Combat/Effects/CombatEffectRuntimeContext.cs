using UnityEngine;

public sealed class MapEffectRuntimeContext
{
    public MapEffectRuntimeContext(CombatEffectManager manager, MapSpecialEffect effect, StageNodeRuntimeData nodeData)
    {
        Manager = manager;
        Effect = effect;
        NodeData = nodeData;
    }

    public CombatEffectManager Manager { get; }
    public MapSpecialEffect Effect { get; }
    public StageNodeRuntimeData NodeData { get; }
}

public sealed class UnitEffectRuntimeContext
{
    public UnitEffectRuntimeContext(CombatEffectManager manager, UnitSpecialEffect effect, Unit owner)
    {
        Manager = manager;
        Effect = effect;
        Owner = owner;
    }

    public CombatEffectManager Manager { get; }
    public UnitSpecialEffect Effect { get; }
    public Unit Owner { get; }

    public int TriggerCount { get; private set; }

    public void MarkTriggered()
    {
        TriggerCount++;
    }
}
