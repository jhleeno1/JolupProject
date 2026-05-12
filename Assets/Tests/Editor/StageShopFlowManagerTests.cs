using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class StageShopFlowManagerTests
{
    private readonly List<UnityEngine.Object> disposableObjects = new List<UnityEngine.Object>();

    private GameObject stageManagerObject;
    private GameObject shopRepositoryObject;
    private GameObject economyObject;

    private StageManager stageManager;
    private RunShopStateRepository shopRepository;
    private RunEconomyManager economyManager;

    [SetUp]
    public void SetUp()
    {
        stageManagerObject = new GameObject("StageShopFlowManagerTests-StageManager");
        shopRepositoryObject = new GameObject("StageShopFlowManagerTests-ShopRepository");
        economyObject = new GameObject("StageShopFlowManagerTests-Economy");

        stageManager = stageManagerObject.AddComponent<StageManager>();
        shopRepository = shopRepositoryObject.AddComponent<RunShopStateRepository>();
        economyManager = economyObject.AddComponent<RunEconomyManager>();

        shopRepository.ResetRun();
        economyManager.ResetRun();
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < disposableObjects.Count; i++)
        {
            if (disposableObjects[i] != null)
                UnityEngine.Object.DestroyImmediate(disposableObjects[i]);
        }

        disposableObjects.Clear();

        if (economyObject != null)
            UnityEngine.Object.DestroyImmediate(economyObject);

        if (shopRepositoryObject != null)
            UnityEngine.Object.DestroyImmediate(shopRepositoryObject);

        if (stageManagerObject != null)
            UnityEngine.Object.DestroyImmediate(stageManagerObject);
    }

    [Test]
    public void GetOrInitializeShopState_ReturnsExistingVisitedStateWithoutReroll()
    {
        ShopOfferData existingOffer = CreateOffer("offer-existing", 3, 1);
        TestShopNodeDefinition nodeDefinition = CreateShopNodeDefinition(existingOffer);
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(3, nodeDefinition);

        ShopNodeState existingState = shopRepository.GetOrCreateState(nodeData.StageNumber, nodeData.NodeId, nodeDefinition.shopPool);
        existingState.isVisited = true;
        existingState.rolledOfferIds.Add(existingOffer.OfferId);
        existingState.SetRemainingStock(existingOffer.OfferId, existingOffer.Stock);

        ShopOfferData ignoredOffer = CreateOffer("offer-ignored", 5, 1);
        nodeDefinition.shopPool.offers.Add(ignoredOffer);

        StageShopFlowManager flowManager = CreateFlowManager();

        ShopNodeState restoredState = flowManager.GetOrInitializeShopState(nodeDefinition, nodeData, nodeDefinition.shopPool);

        Assert.That(restoredState, Is.SameAs(existingState));
        Assert.That(restoredState.rolledOfferIds, Has.Count.EqualTo(1));
        Assert.That(restoredState.rolledOfferIds[0], Is.EqualTo(existingOffer.OfferId));
        Assert.That(restoredState.GetRemainingStock(existingOffer.OfferId), Is.EqualTo(1));
    }

    [Test]
    public void TryPurchaseShopOffer_SpendsGoldAndMarksPurchaseWhenRewardApplies()
    {
        economyManager.InitializeFromLoad(10);

        ShopOfferData offer = CreateOffer("offer-success", 4, 2);
        ShopNodeState shopState = new ShopNodeState();
        shopState.rolledOfferIds.Add(offer.OfferId);
        shopState.SetRemainingStock(offer.OfferId, offer.Stock);

        StageShopFlowManager flowManager = CreateFlowManager();

        bool purchased = flowManager.TryPurchaseShopOffer(shopState, offer);

        Assert.That(purchased, Is.True);
        Assert.That(economyManager.CurrentGold, Is.EqualTo(6));
        Assert.That(shopState.GetRemainingStock(offer.OfferId), Is.EqualTo(1));
        Assert.That(shopState.HasPurchased(offer.OfferId), Is.True);
    }

    [Test]
    public void TryPurchaseShopOffer_RestoresGoldWhenRewardApplicationFailsAfterSpend()
    {
        economyManager.InitializeFromLoad(10);

        ShopOfferData offer = CreateOffer("offer-rollback", 4, 1);
        ShopNodeState shopState = new ShopNodeState();
        shopState.rolledOfferIds.Add(offer.OfferId);
        shopState.SetRemainingStock(offer.OfferId, offer.Stock);

        StageShopFlowManager flowManager = CreateFlowManager(
            canApplyReward: _ => RewardApplicationResult.Success(),
            applyReward: _ => RewardApplicationResult.Failure("apply failed"));

        bool purchased = flowManager.TryPurchaseShopOffer(shopState, offer);

        Assert.That(purchased, Is.False);
        Assert.That(economyManager.CurrentGold, Is.EqualTo(10));
        Assert.That(shopState.GetRemainingStock(offer.OfferId), Is.EqualTo(1));
        Assert.That(shopState.HasPurchased(offer.OfferId), Is.False);
    }

    [Test]
    public void GetOrInitializeShopState_SkipsOfferMarkedOncePerRunWhenItAlreadyAppeared()
    {
        ShopOfferData oncePerRunOffer = CreateOffer("offer-once", 3, 1);
        oncePerRunOffer.canAppearOncePerRun = true;

        TestShopNodeDefinition previousNodeDefinition = CreateShopNodeDefinition(oncePerRunOffer);
        StageNodeRuntimeData previousNodeData = new StageNodeRuntimeData(2, previousNodeDefinition);
        ShopNodeState previousState = shopRepository.GetOrCreateState(previousNodeData.StageNumber, previousNodeData.NodeId, previousNodeDefinition.shopPool);
        previousState.isVisited = true;
        previousState.rolledOfferIds.Add(oncePerRunOffer.OfferId);
        previousState.SetRemainingStock(oncePerRunOffer.OfferId, oncePerRunOffer.Stock);

        TestShopNodeDefinition nextNodeDefinition = CreateShopNodeDefinition(oncePerRunOffer);
        StageNodeRuntimeData nextNodeData = new StageNodeRuntimeData(3, nextNodeDefinition);

        StageShopFlowManager flowManager = CreateFlowManager();

        ShopNodeState nextState = flowManager.GetOrInitializeShopState(nextNodeDefinition, nextNodeData, nextNodeDefinition.shopPool);

        Assert.That(nextState.rolledOfferIds, Is.Empty);
    }

    [Test]
    public void GetOrInitializeShopState_DoesNotRollZeroWeightOffers()
    {
        ShopOfferData zeroWeightOffer = CreateOffer("offer-zero-weight", 3, 1);
        zeroWeightOffer.weight = 0;

        TestShopNodeDefinition nodeDefinition = CreateShopNodeDefinition(zeroWeightOffer);
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(4, nodeDefinition);

        StageShopFlowManager flowManager = CreateFlowManager();

        ShopNodeState shopState = flowManager.GetOrInitializeShopState(nodeDefinition, nodeData, nodeDefinition.shopPool);

        Assert.That(shopState.rolledOfferIds, Is.Empty);
    }

    private StageShopFlowManager CreateFlowManager(
        Func<RewardData, RewardApplicationResult> canApplyReward = null,
        Func<RewardData, RewardApplicationResult> applyReward = null)
    {
        return new StageShopFlowManager(
            stageManager,
            () => null,
            canApplyReward ?? (_ => RewardApplicationResult.Success()),
            applyReward ?? (_ => RewardApplicationResult.Success()),
            _ => { },
            null);
    }

    private TestShopNodeDefinition CreateShopNodeDefinition(params ShopOfferData[] offers)
    {
        TestShopNodeDefinition nodeDefinition = CreateScriptable<TestShopNodeDefinition>("test-shop-node");
        ShopPoolData shopPool = CreateScriptable<ShopPoolData>("test-shop-pool");
        shopPool.drawCount = Mathf.Max(1, offers.Length);
        shopPool.offers.AddRange(offers);
        nodeDefinition.shopPool = shopPool;
        return nodeDefinition;
    }

    private ShopOfferData CreateOffer(string offerId, int baseCost, int stock)
    {
        RewardData rewardData = CreateScriptable<RewardData>($"reward-{offerId}");
        rewardData.rewardType = RewardType.ResourcePlaceholder;
        rewardData.title = offerId;

        ShopOfferData offer = CreateScriptable<ShopOfferData>(offerId);
        offer.offerId = offerId;
        offer.reward = rewardData;
        offer.baseCost = baseCost;
        offer.stock = stock;
        offer.weight = 1;
        return offer;
    }

    private T CreateScriptable<T>(string assetName) where T : ScriptableObject
    {
        T instance = ScriptableObject.CreateInstance<T>();
        instance.name = assetName;
        disposableObjects.Add(instance);
        return instance;
    }

    private class TestShopNodeDefinition : StageNodeDefinition
    {
        public ShopPoolData shopPool;

        public override ShopPoolData ResolveShopPool(IStageExecutionContext executionContext, int stageNumber)
        {
            return shopPool;
        }
    }
}
