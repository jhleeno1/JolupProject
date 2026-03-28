using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StageNodeGenerationTable", menuName = "ScriptableData/Stage/Stage Node Generation Table")]
public class StageNodeGenerationTable : ScriptableObject
{
    [SerializeField] private List<WeightedStageNodeEntry> entries = new List<WeightedStageNodeEntry>();

    public StageNodeDefinition GetRandomNodeForStage(int stageNumber)
    {
        List<WeightedStageNodeEntry> candidates = new List<WeightedStageNodeEntry>();
        int totalWeight = 0;

        foreach (WeightedStageNodeEntry entry in entries)
        {
            if (entry == null || entry.nodeDefinition == null || entry.weight <= 0 || !entry.Matches(stageNumber))
                continue;

            candidates.Add(entry);
            totalWeight += entry.weight;
        }

        if (totalWeight <= 0)
            return null;

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int accumulatedWeight = 0;

        foreach (WeightedStageNodeEntry entry in candidates)
        {
            accumulatedWeight += entry.weight;
            if (roll < accumulatedWeight)
                return entry.nodeDefinition;
        }

        return candidates[candidates.Count - 1].nodeDefinition;
    }
}

[Serializable]
public class WeightedStageNodeEntry
{
    public StageNodeDefinition nodeDefinition;
    [Min(0)] public int weight = 1;
    [Min(1)] public int minStage = 2;
    [Min(1)] public int maxStage = 8;
    public List<int> specificStages = new List<int>();

    public bool Matches(int stageNumber)
    {
        if (specificStages != null && specificStages.Count > 0)
            return specificStages.Contains(stageNumber);

        return stageNumber >= minStage && stageNumber <= maxStage;
    }
}
