using System.Collections;

public partial class StageManager
{
    private StageRewardFlowManager rewardFlowManager;

    private StageRewardFlowManager RewardFlowManager => rewardFlowManager ??= new StageRewardFlowManager(
        this,
        rewardStageTable,
        fallbackRewardPool,
        () => BattleFlowManager.GetAliveAllies(),
        () => BattleFlowManager.FullHealLivingAllies(),
        () => ResolveRewardUIManager(),
        message => UpdateDebugText(message),
        () => CompleteCurrentNode());

    public IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return RewardFlowManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData);
    }

    public RewardPoolData ResolveRewardPool(int stage)
    {
        return RewardFlowManager.ResolveRewardPool(stage);
    }
}
