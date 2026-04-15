using System.Collections;

public partial class StageManager
{
    private StageBattleFlowManager battleFlowManager;

    private StageBattleFlowManager BattleFlowManager => battleFlowManager ??= new StageBattleFlowManager(
        this,
        () => BattleManager.Instance,
        message => UpdateDebugText(message),
        () => CompleteCurrentNode());

    public IEnumerator ExecuteBattleNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return BattleFlowManager.ExecuteBattleNode(nodeDefinition, nodeData);
    }

    public void FullHealLivingAllies()
    {
        BattleFlowManager.FullHealLivingAllies();
    }
}
