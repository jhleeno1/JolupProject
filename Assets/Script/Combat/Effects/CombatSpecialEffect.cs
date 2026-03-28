using UnityEngine;

public enum CombatEffectTargetScope
{
    AllUnits,
    AlliesOnly,
    EnemiesOnly
}

public abstract class CombatSpecialEffect : ScriptableObject
{
    [SerializeField] private string effectId = "special_effect";
    [SerializeField] private string effectName = "Special Effect";
    [TextArea]
    [SerializeField] private string description;

    public string EffectId => string.IsNullOrWhiteSpace(effectId) ? name : effectId;
    public string EffectName => string.IsNullOrWhiteSpace(effectName) ? name : effectName;
    public string Description => description;
}
