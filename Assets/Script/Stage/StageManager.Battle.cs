using System.Collections;

public partial class StageManager
{
    // 전투 노드의 세부 진행은 전용 FlowManager에 위임합니다.
    private StageBattleFlowManager battleFlowManager;

    // 필요한 시점에 생성해 StageManager와 BattleManager 접근 콜백을 연결합니다.
    private StageBattleFlowManager BattleFlowManager => battleFlowManager ??= new StageBattleFlowManager(
        this,
        () => BattleManager.Instance,
        message => UpdateDebugText(message),
        () => CompleteCurrentNode());

    public IEnumerator ExecuteBattleNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        // StageNodeDefinition에서 전투 노드로 판정된 경우 호출되는 진입점입니다.
        yield return BattleFlowManager.ExecuteBattleNode(nodeDefinition, nodeData);
    }

    public void FullHealLivingAllies()
    {
        // 자동 진행/보상 노드 등에서 생존 아군 회복이 필요할 때 사용하는 공용 래퍼입니다.
        BattleFlowManager.FullHealLivingAllies();
    }
}
