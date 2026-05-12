using UnityEngine;

public partial class StageManager
{
    /// <summary>
    /// 상점형 노드 실행을 담당하는 기본 서비스입니다.
    /// </summary>
    private StageShopFlowManager shopFlowManager;

    /// <summary>
    /// 상점 실행 서비스 인스턴스를 지연 생성해 반환합니다.
    /// </summary>
    private StageShopFlowManager ShopFlowManager => shopFlowManager ??= new StageShopFlowManager(
        this,
        ResolveRewardUIManager,
        rewardData => GetService<IStageRewardExecutor>() != null
            ? GetService<IStageRewardExecutor>().CanApplyReward(rewardData)
            : RewardApplicationResult.Failure("Reward executor is missing."),
        rewardData => GetService<IStageRewardExecutor>() != null
            ? GetService<IStageRewardExecutor>().ApplyReward(rewardData)
            : RewardApplicationResult.Failure("Reward executor is missing."),
        UpdateDebugText,
        fallbackShopPool);

    /// <summary>
    /// 상점 노드 실행 서비스를 공통 레지스트리에 등록합니다.
    /// </summary>
    partial void RegisterShopExecutionService(StageExecutionServiceRegistry registry)
    {
        registry.Register<IStageShopExecutor>(ShopFlowManager);
    }

    /// <summary>
    /// 보상과 상점 노드에서 사용할 보상 UI를 반환합니다.
    /// </summary>
    private RewardUIManager ResolveRewardUIManager()
    {
        return rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
    }

}
