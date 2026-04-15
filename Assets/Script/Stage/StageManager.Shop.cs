using System.Collections;
using UnityEngine;

public partial class StageManager
{
    private StageShopFlowManager shopFlowManager;

    private StageShopFlowManager ShopFlowManager => shopFlowManager ??= new StageShopFlowManager(
        this,
        ResolveRewardUIManager,
        RewardFlowManager.CanApplyReward,
        RewardFlowManager.ApplyReward,
        UpdateDebugText);

    public IEnumerator ExecuteShopNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return ShopFlowManager.ExecuteShopNode(nodeDefinition, nodeData);
    }

    public ShopPoolData ResolveShopPool(int stage)
    {
        if (fallbackShopPool == null)
            Debug.LogWarning($"[StageManager] No ShopPoolData is assigned for stage {stage}.");

        return fallbackShopPool;
    }

    private RewardUIManager ResolveRewardUIManager()
    {
        return rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
    }

    private int GetCurrentGold()
    {
        return RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : 0;
    }
}
