using System.Collections.Generic;
using UnityEngine;

public static class StageProgressionUtility
{
    public const int StageCycleLength = 10;
    public const int StartBattleOffset = 1;
    public const int BossBattleOffset = 9;
    public const int OptionalRewardOffset = 0;

    public static StageNodeType GetStageNodeType(int stageNumber)
    {
        if (stageNumber <= 0)
            return StageNodeType.Unknown;

        int cyclePosition = stageNumber % StageCycleLength;

        if (cyclePosition == StartBattleOffset)
            return StageNodeType.StartBattle;

        if (cyclePosition == BossBattleOffset)
            return StageNodeType.BossBattle;

        if (cyclePosition == OptionalRewardOffset)
            return StageNodeType.OptionalReward;

        return StageNodeType.RandomEncounter;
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
