using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageShopFlowManager : IStageShopExecutor
{
    private readonly IStageExecutionContext executionContext;
    private readonly Func<RewardUIManager> resolveRewardUIManager;
    private readonly Func<RewardData, RewardApplicationResult> canApplyReward;
    private readonly Func<RewardData, RewardApplicationResult> applyReward;
    private readonly Action<string> updateDebugText;
    private readonly ShopPoolData fallbackShopPool;

    public StageShopFlowManager(
        IStageExecutionContext executionContext,
        Func<RewardUIManager> resolveRewardUIManager,
        Func<RewardData, RewardApplicationResult> canApplyReward,
        Func<RewardData, RewardApplicationResult> applyReward,
        Action<string> updateDebugText,
        ShopPoolData fallbackShopPool)
    {
        this.executionContext = executionContext;
        this.resolveRewardUIManager = resolveRewardUIManager;
        this.canApplyReward = canApplyReward;
        this.applyReward = applyReward;
        this.updateDebugText = updateDebugText;
        this.fallbackShopPool = fallbackShopPool;
    }

    public ShopPoolData ResolveShopPool(int stage)
    {
        if (fallbackShopPool == null)
            Debug.LogWarning($"[StageManager] No ShopPoolData is assigned for stage {stage}.");

        return fallbackShopPool;
    }

    public IEnumerator ExecuteShopNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        ShopPoolData shopPool = nodeDefinition.ResolveShopPool(executionContext, nodeData.StageNumber);
        ShopNodeState shopState = GetOrInitializeShopState(nodeDefinition, nodeData, shopPool);
        List<ShopOfferData> shopOptions = BuildShopOptionsFromState(shopState, shopPool);
        RewardUIManager popupManager = resolveRewardUIManager();
        string popupTitle = nodeDefinition.ResolvePopupTitle();
        string popupMessage = nodeDefinition.ResolvePopupMessage();
        bool shopClosed = false;

        Debug.Log($"[StageManager] Entering shop on stage {nodeData.StageNumber} with {GetCurrentGold()} gold.");
        updateDebugText($"Stage {nodeData.StageNumber} - {nodeDefinition.DisplayName}");

        if (popupManager != null && popupManager.IsReady && shopOptions.Count > 0)
        {
            popupManager.ShowShopPopup(
                shopOptions,
                GetCurrentGold(),
                shopOffer => CanPurchaseShopOffer(shopState, shopOffer),
                shopOffer =>
                {
                    if (!TryPurchaseShopOffer(shopState, shopOffer))
                        return;

                    shopOptions = BuildShopOptionsFromState(shopState, shopPool);

                    if (shopOptions.Count == 0)
                    {
                        popupManager.HideRewardPopup();
                        shopClosed = true;
                        return;
                    }

                    popupManager.RefreshShopPopup(
                        shopOptions,
                        GetCurrentGold(),
                        nextOffer => CanPurchaseShopOffer(shopState, nextOffer),
                        popupTitle,
                        popupMessage);
                },
                () => shopClosed = true,
                popupTitle,
                popupMessage);

            yield return new WaitUntil(() => shopClosed);
        }
        else
        {
            if (shopOptions.Count == 0)
            {
                Debug.LogWarning($"[StageManager] No shop offers are configured for stage {nodeData.StageNumber}.");
            }
            else
            {
                Debug.LogWarning("[StageManager] Shop UI is not ready, so the shop node will be skipped.");
            }
        }

        yield return new WaitForSeconds(0.75f);
        executionContext.CompleteCurrentNode();
    }

    public ShopNodeState GetOrInitializeShopState(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData, ShopPoolData shopPool)
    {
        if (nodeData == null || shopPool == null || RunShopStateRepository.Instance == null)
            return null;

        ShopNodeState shopState = RunShopStateRepository.Instance.GetOrCreateState(nodeData.StageNumber, nodeData.NodeId, shopPool);
        if (shopState.isVisited && shopState.rolledOfferIds.Count > 0)
            return shopState;

        shopState.isVisited = true;
        shopState.rolledOfferIds.Clear();
        shopState.purchasedOfferIds.Clear();
        shopState.remainingStocks.Clear();

        List<ShopOfferData> rolledOffers = GenerateRandomShopOptions(nodeDefinition, nodeData.StageNumber);
        for (int i = 0; i < rolledOffers.Count; i++)
        {
            ShopOfferData shopOffer = rolledOffers[i];
            if (shopOffer == null)
                continue;

            string offerId = shopOffer.OfferId;
            if (string.IsNullOrWhiteSpace(offerId))
                continue;

            shopState.rolledOfferIds.Add(offerId);
            shopState.SetRemainingStock(offerId, shopOffer.Stock);
        }

        return shopState;
    }

    public bool TryPurchaseShopOffer(ShopNodeState shopState, ShopOfferData shopOffer)
    {
        if (!CanPurchaseShopOffer(shopState, shopOffer))
            return false;

        RewardApplicationResult validation = canApplyReward(shopOffer.Reward);
        if (!validation.CanApply)
        {
            Debug.LogWarning($"[StageManager] Purchase blocked for [{shopOffer.DisplayTitle}]: {validation.failureReason}");
            return false;
        }

        if (!RunEconomyManager.Instance.TrySpendGold(shopOffer.BaseCost))
            return false;

        RewardApplicationResult applyResult = applyReward(shopOffer.Reward);
        if (!applyResult.CanApply)
        {
            RunEconomyManager.Instance.AddGold(shopOffer.BaseCost);
            Debug.LogWarning($"[StageManager] Purchase rolled back for [{shopOffer.DisplayTitle}]: {applyResult.failureReason}");
            return false;
        }

        UpdateShopStateAfterPurchase(shopState, shopOffer);
        updateDebugText($"Purchased {shopOffer.DisplayTitle} for {shopOffer.BaseCost} gold. Gold left: {GetCurrentGold()}");
        return true;
    }

    private List<ShopOfferData> GenerateRandomShopOptions(StageNodeDefinition nodeDefinition, int stage)
    {
        ShopPoolData shopPool = nodeDefinition.ResolveShopPool(executionContext, stage);
        List<ShopOfferData> selectedOptions = new List<ShopOfferData>();

        if (shopPool == null)
            return selectedOptions;

        List<ShopOfferData> candidateOffers = new List<ShopOfferData>();
        if (shopPool.offers != null)
        {
            foreach (ShopOfferData shopOffer in shopPool.offers)
            {
                if (CanRollShopOffer(shopOffer))
                    candidateOffers.Add(shopOffer);
            }
        }

        int drawCount = shopPool.drawCount > 0 ? shopPool.drawCount : 3;
        int selectCount = Mathf.Min(drawCount, candidateOffers.Count);

        for (int i = 0; i < selectCount; i++)
        {
            int randomIndex = DrawWeightedOfferIndex(candidateOffers);
            if (randomIndex < 0)
                break;

            selectedOptions.Add(candidateOffers[randomIndex]);
            candidateOffers.RemoveAt(randomIndex);
        }

        return selectedOptions;
    }

    private bool CanRollShopOffer(ShopOfferData shopOffer)
    {
        if (shopOffer == null || shopOffer.Reward == null || shopOffer.Weight <= 0)
            return false;

        if (!shopOffer.CanAppearOncePerRun)
            return true;

        return RunShopStateRepository.Instance == null || !RunShopStateRepository.Instance.HasOfferAppearedThisRun(shopOffer.OfferId);
    }

    private int DrawWeightedOfferIndex(List<ShopOfferData> candidateOffers)
    {
        int totalWeight = 0;
        for (int i = 0; i < candidateOffers.Count; i++)
        {
            ShopOfferData shopOffer = candidateOffers[i];
            if (shopOffer != null)
                totalWeight += shopOffer.Weight;
        }

        if (totalWeight <= 0)
            return -1;

        int randomValue = UnityEngine.Random.Range(0, totalWeight);
        int cumulativeWeight = 0;

        for (int i = 0; i < candidateOffers.Count; i++)
        {
            ShopOfferData shopOffer = candidateOffers[i];
            if (shopOffer == null || shopOffer.Weight <= 0)
                continue;

            cumulativeWeight += shopOffer.Weight;
            if (randomValue < cumulativeWeight)
                return i;
        }

        return -1;
    }

    private List<ShopOfferData> BuildShopOptionsFromState(ShopNodeState shopState, ShopPoolData shopPool)
    {
        List<ShopOfferData> resolvedOffers = new List<ShopOfferData>();
        if (shopState == null || shopPool == null)
            return resolvedOffers;

        for (int i = 0; i < shopState.rolledOfferIds.Count; i++)
        {
            ShopOfferData shopOffer = FindOfferById(shopPool, shopState.rolledOfferIds[i]);
            if (shopOffer == null)
                continue;

            if (shopState.GetRemainingStock(shopOffer.OfferId) <= 0)
                continue;

            resolvedOffers.Add(shopOffer);
        }

        return resolvedOffers;
    }

    private ShopOfferData FindOfferById(ShopPoolData shopPool, string offerId)
    {
        if (shopPool == null || string.IsNullOrWhiteSpace(offerId) || shopPool.offers == null)
            return null;

        for (int i = 0; i < shopPool.offers.Count; i++)
        {
            ShopOfferData shopOffer = shopPool.offers[i];
            if (shopOffer != null && string.Equals(shopOffer.OfferId, offerId, StringComparison.Ordinal))
                return shopOffer;
        }

        Debug.LogWarning($"[StageManager] Shop offer [{offerId}] could not be restored from pool [{shopPool.DisplayName}].");
        return null;
    }

    private bool CanPurchaseShopOffer(ShopNodeState shopState, ShopOfferData shopOffer)
    {
        if (shopState == null || shopOffer == null || shopOffer.Reward == null || RunEconomyManager.Instance == null)
            return false;

        if (!RunEconomyManager.Instance.CanAfford(shopOffer.BaseCost))
            return false;

        if (shopState.GetRemainingStock(shopOffer.OfferId) <= 0)
            return false;

        if (shopOffer.IsUnique && shopState.HasPurchased(shopOffer.OfferId))
            return false;

        return canApplyReward(shopOffer.Reward).CanApply;
    }

    private void UpdateShopStateAfterPurchase(ShopNodeState shopState, ShopOfferData shopOffer)
    {
        if (shopState == null || shopOffer == null)
            return;

        string offerId = shopOffer.OfferId;
        int nextStock = Mathf.Max(0, shopState.GetRemainingStock(offerId) - 1);
        shopState.SetRemainingStock(offerId, nextStock);
        shopState.MarkPurchased(offerId);
    }

    private int GetCurrentGold()
    {
        return RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : 0;
    }
}
