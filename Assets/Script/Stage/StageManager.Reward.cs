using System.Collections.Generic;

public partial class StageManager
{
    /// <summary>
    /// 보상형 노드 실행과 보상 적용을 담당하는 기본 서비스입니다.
    /// </summary>
    private StageRewardFlowManager rewardFlowManager;

    /// <summary>
    /// 보상 실행 서비스 인스턴스를 지연 생성해 반환합니다.
    /// </summary>
    private StageRewardFlowManager RewardFlowManager => rewardFlowManager ??= new StageRewardFlowManager(
        this,
        rewardStageTable,
        fallbackRewardPool,
        () => GetService<IStageBattleExecutor>() != null ? GetService<IStageBattleExecutor>().GetAliveAllies() : new List<Unit>(),
        () => GetService<IStageBattleExecutor>()?.FullHealLivingAllies(),
        () => ResolveRewardUIManager(),
        message => UpdateDebugText(message),
        () => CompleteCurrentNode());

    /// <summary>
    /// 보상 노드 실행 서비스를 공통 레지스트리에 등록합니다.
    /// </summary>
    partial void RegisterRewardExecutionService(StageExecutionServiceRegistry registry)
    {
        registry.Register<IStageRewardExecutor>(RewardFlowManager);
    }
}
