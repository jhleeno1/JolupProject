using System.Collections;

public partial class StageManager
{
    // 보상 선택 노드의 보상 풀 계산, UI 표시, 보상 적용을 담당합니다.
    private StageRewardFlowManager rewardFlowManager;

    // 보상 처리에 필요한 전투 생존자 정보, 회복, UI, 노드 완료 콜백을 연결합니다.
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
        // 보상 선택 노드 실행을 전용 FlowManager에 위임합니다.
        yield return RewardFlowManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData);
    }

    public RewardPoolData ResolveRewardPool(int stage)
    {
        // 스테이지 번호에 맞는 보상 풀을 찾고, 없으면 fallback 풀을 사용합니다.
        return RewardFlowManager.ResolveRewardPool(stage);
    }
}
