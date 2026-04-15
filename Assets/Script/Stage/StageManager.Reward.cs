using System.Collections;

public partial class StageManager
{
    private StageRewardFlowManager rewardFlowManager;

    private StageRewardFlowManager RewardFlowManager => rewardFlowManager ??= new StageRewardFlowManager(
        ResolveRewardUIManager,
        ApplyReward,
        GenerateRandomRewardOptions,
        FullHealLivingAllies,
        UpdateDebugText,
        CompleteCurrentNode);

    public IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return RewardFlowManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData);
    }
}
