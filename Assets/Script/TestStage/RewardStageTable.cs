using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RewardStageTable", menuName = "ScriptableData/Rewards/Reward Stage Table")]
public class RewardStageTable : ScriptableObject
{
    public RewardPoolData defaultPool;
    public List<RewardStageRange> stageRanges = new List<RewardStageRange>();

    public RewardPoolData GetPoolForStage(int stage)
    {
        if (stageRanges != null)
        {
            foreach (RewardStageRange stageRange in stageRanges)
            {
                if (stageRange != null && stageRange.rewardPool != null && stageRange.Matches(stage))
                    return stageRange.rewardPool;
            }
        }

        return defaultPool;
    }
}
