using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RewardPoolData", menuName = "ScriptableData/Rewards/Reward Pool Data")]
public class RewardPoolData : ScriptableObject
{
    public string poolName;
    [Min(1)] public int drawCount = 3;
    public List<RewardData> rewards = new List<RewardData>();

    public string DisplayName => string.IsNullOrWhiteSpace(poolName) ? name : poolName;
}
