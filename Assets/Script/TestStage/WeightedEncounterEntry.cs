using System;
using UnityEngine;

[Serializable]
public class WeightedEncounterEntry
{
    public EncounterType encounterType = EncounterType.NormalBattle;
    [Min(0)] public int weight = 1;

    public bool IsValid => encounterType != EncounterType.None && weight > 0;
}
