using System.Collections.Generic;
using UnityEngine;

public static class StageProgressionUtility
{
    public const int StageCycleLength = 10;
    public const int StartOffset = 1;
    public const int BossOffset = 9;
    public const int RewardOffset = 0;

    public static StageNodeType GetStageNodeType(int stageNumber)
    {
        if (stageNumber <= 0)
            return StageNodeType.Battle;

        int cyclePosition = stageNumber % StageCycleLength;

        if (cyclePosition == StartOffset)
            return StageNodeType.Start;

        if (cyclePosition == BossOffset)
            return StageNodeType.Boss;

        if (cyclePosition == RewardOffset)
            return StageNodeType.Reward;

        return StageNodeType.Battle;
    }

    public static EncounterType RollEncounterType(IReadOnlyList<WeightedEncounterEntry> entries)
    {
        if (entries == null || entries.Count == 0)
            return EncounterType.NormalBattle;

        int totalWeight = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            WeightedEncounterEntry entry = entries[i];
            if (entry != null && entry.IsValid)
                totalWeight += entry.weight;
        }

        if (totalWeight <= 0)
            return EncounterType.NormalBattle;

        int roll = Random.Range(0, totalWeight);
        int cumulativeWeight = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            WeightedEncounterEntry entry = entries[i];
            if (entry == null || !entry.IsValid)
                continue;

            cumulativeWeight += entry.weight;
            if (roll < cumulativeWeight)
                return entry.encounterType;
        }

        return EncounterType.NormalBattle;
    }
}
