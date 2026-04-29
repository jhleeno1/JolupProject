using System.Collections;
using UnityEngine;

public partial class StageManager
{
    // 상점 노드의 상품 표시, 구매 가능 여부 판단, 보상 적용 흐름을 담당합니다.
    private StageShopFlowManager shopFlowManager;

    // 상점은 보상 UI와 보상 적용 로직을 재사용하므로 RewardFlowManager 콜백을 함께 연결합니다.
    private StageShopFlowManager ShopFlowManager => shopFlowManager ??= new StageShopFlowManager(
        this,
        ResolveRewardUIManager,
        RewardFlowManager.CanApplyReward,
        RewardFlowManager.ApplyReward,
        UpdateDebugText);

    public IEnumerator ExecuteShopNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        // 상점 노드 실행을 전용 FlowManager에 위임합니다.
        yield return ShopFlowManager.ExecuteShopNode(nodeDefinition, nodeData);
    }

    public ShopPoolData ResolveShopPool(int stage)
    {
        // 현재 구조에서는 스테이지별 테이블 대신 fallback 상점 풀을 사용합니다.
        if (fallbackShopPool == null)
            Debug.LogWarning($"[StageManager] No ShopPoolData is assigned for stage {stage}.");

        return fallbackShopPool;
    }

    private RewardUIManager ResolveRewardUIManager()
    {
        // 인스펙터에 지정된 UI가 없으면 씬에서 RewardUIManager를 찾아 사용합니다.
        return rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
    }

    private int GetCurrentGold()
    {
        // 경제 매니저가 아직 없을 수 있는 상황에서는 0골드로 안전하게 처리합니다.
        return RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : 0;
    }
}
