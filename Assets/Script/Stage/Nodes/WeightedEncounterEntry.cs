using System;
using UnityEngine;

/// <summary>
/// 무작위 조우 후보의 종류를 나타냅니다.
/// </summary>
public enum EncounterType
{
    None = 0,
    NormalBattle = 1,
    EliteBattle = 2,
    BossBattle = 3,
    Rest = 4,
    Shop = 5,
    SpecialEvent = 6,
    RewardEvent = 7
}

[Serializable]
public class WeightedEncounterEntry
{
    public EncounterType encounterType = EncounterType.NormalBattle;
    [Min(0)] public int weight = 1;

    public bool IsValid => encounterType != EncounterType.None && weight > 0;
}
