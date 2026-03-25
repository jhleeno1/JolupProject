using System;
using UnityEngine;

[Serializable]
public class RewardStageRange
{
    [Min(1)] public int startStage = 10;
    [Min(1)] public int endStage = 19;
    public RewardPoolData rewardPool;

    public bool Matches(int stage)
    {
        return stage >= startStage && stage <= endStage;
    }
}
