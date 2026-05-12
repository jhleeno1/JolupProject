using UnityEngine;

[CreateAssetMenu(fileName = "RewardSelectionStageNode", menuName = "ScriptableData/Stage/Reward Selection Stage Node")]
public class RewardSelectionStageNodeDefinition : StageNodeDefinition
{
    [Header("Reward Selection")]
    [SerializeField] private string popupTitle = "보상 선택";
    [SerializeField] private string popupMessage = "아래 보상 중 하나를 선택하세요.";
    [SerializeField] private bool fullHealAlliesBeforeReward = true;
    [SerializeField] private RewardPoolData rewardPoolOverride;

    public override RewardPoolData ResolveRewardPool(IStageExecutionContext executionContext, int stageNumber)
    {
        return rewardPoolOverride != null ? rewardPoolOverride : base.ResolveRewardPool(executionContext, stageNumber);
    }

    public override string ResolvePopupTitle()
    {
        return string.IsNullOrWhiteSpace(popupTitle) ? base.ResolvePopupTitle() : popupTitle;
    }

    public override string ResolvePopupMessage()
    {
        return string.IsNullOrWhiteSpace(popupMessage) ? base.ResolvePopupMessage() : popupMessage;
    }

    public override bool ShouldFullHealAlliesBeforeReward()
    {
        return fullHealAlliesBeforeReward;
    }
}
