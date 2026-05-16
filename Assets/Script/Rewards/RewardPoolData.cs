using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WeightedRewardEntry
{
    public RewardData reward;
    [Min(0)] public int weight = 1;

    public WeightedRewardEntry()
    {
    }

    public WeightedRewardEntry(RewardData reward, int weight)
    {
        this.reward = reward;
        this.weight = weight;
    }

    public RewardData Reward => reward;
    public int Weight => Mathf.Max(0, weight);
    public bool IsValid => reward != null && Weight > 0;
}

[CreateAssetMenu(fileName = "RewardPoolData", menuName = "ScriptableData/Rewards/Reward Pool Data")]
public class RewardPoolData : ScriptableObject
{
    public string poolName;
    [Min(1)] public int drawCount = 3;
    public List<WeightedRewardEntry> weightedRewards = new List<WeightedRewardEntry>();
    public List<RewardData> rewards = new List<RewardData>();

    public string DisplayName => string.IsNullOrWhiteSpace(poolName) ? name : poolName;

    private void OnValidate()
    {
        drawCount = Mathf.Max(1, drawCount);

        if (weightedRewards == null)
            return;

        for (int i = 0; i < weightedRewards.Count; i++)
        {
            WeightedRewardEntry entry = weightedRewards[i];
            if (entry != null)
                entry.weight = Mathf.Max(0, entry.weight);
        }
    }
}
