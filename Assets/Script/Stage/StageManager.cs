using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageManager : Singleton<StageManager>
{
    [Header("Fallback Target/Enemy Data")]
    [Tooltip("Fallback enemy data used when a battle node does not provide its own enemy.")]
    public UnitData stageEnemyData;
    [SerializeField] private UnitData bossEnemyData;

    [Header("Reward UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;
    [SerializeField] private RewardPoolData fallbackRewardPool;

    [Header("Shop Data")]
    [SerializeField] private ShopPoolData fallbackShopPool;

    private bool rewardSelectionCompleted;
    private bool nodeCompletionScheduled;
    private RewardData selectedRewardData;
    private StageNodeRuntimeData currentNodeData;

    public UnitData DefaultBattleEnemyData => stageEnemyData != null ? stageEnemyData : (BattleManager.Instance != null ? BattleManager.Instance.enemyUnit : null);
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;

    // 옵저버용 이벤트
    public event System.Action OnStageFinished;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>
    /// StageRouteManager에서 호출되어 특정 노드의 실행을 시작합니다.
    /// </summary>
    public void ExecuteNode(StageNodeRuntimeData nodeData)
    {
        if (nodeData == null || nodeData.Definition == null)
        {
            Debug.LogWarning("[StageManager] ExecuteNode: 전달받은 노드 데이터가 올바르지 않습니다.");
            return;
        }

        currentNodeData = nodeData;
        nodeCompletionScheduled = false;

        OnStageNodeEntered?.Invoke(nodeData);
        StartCoroutine(RunCurrentNode(nodeData));
    }

    private IEnumerator RunCurrentNode(StageNodeRuntimeData nodeData)
    {
        Debug.Log($"[StageManager] Executing Node Logic: Stage {nodeData.StageNumber}: {nodeData.DisplayName} ({nodeData.NodeType})");
        yield return nodeData.Definition.Execute(this, nodeData);
    }

    public void CompleteCurrentNode()
    {
        if (currentNodeData == null || currentNodeData.IsCompleted || nodeCompletionScheduled)
            return;

        nodeCompletionScheduled = true;
        currentNodeData.MarkCompleted();
        
        OnStageFinished?.Invoke();

        // 현재 스테이지 노드의 작업(전투/보상/이벤트)가 끝났으므로, RouteManager를 호출해 다음 노드로 넘깁니다.
        if (StageRouteManager.Instance != null)
        {
            StageRouteManager.Instance.MoveToNextNode();
        }
    }

    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentNodeData.StageNumber} battle cleared.");
        Debug.Log($"[StageManager] Gold after clearing stage {currentNodeData.StageNumber}: {GetCurrentGold()}");
        UpdateDebugText($"Stage {currentNodeData.StageNumber} Cleared!");

        if (currentNodeData != null && currentNodeData.Definition != null && currentNodeData.Definition.CompletesOnBattleClear)
            CompleteCurrentNode();
    }

    public void GameOver()
    {
        UpdateDebugText("Player Dead. Game Over!");
        // 패배 처리 등
    }

    #region Node Behaviours (Execution)

    public IEnumerator ExecuteAutoAdvanceNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesOnEnter())
            FullHealLivingAllies();

        UpdateDebugText(nodeDefinition.ResolveEnterMessage(nodeData));
        yield return new WaitForSeconds(Mathf.Max(0f, nodeDefinition.ResolveAutoAdvanceDelay()));
        
        CompleteCurrentNode();
    }

    public IEnumerator ExecuteBattleNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        BattleManager testLogic = BattleManager.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] BattleManager instance was not found.");
            CompleteCurrentNode();
            yield break;
        }

        UnitData enemyData = nodeDefinition.ResolveEnemyData(this);
        if (enemyData == null)
        {
            Debug.LogWarning($"[StageManager] Enemy data is missing for node [{nodeDefinition.DisplayName}].");
            CompleteCurrentNode();
            yield break;
        }

        ResetAlliesForNextBattle();
        PrepareAlliesForBattleStart();
        
        UpdateDebugText($"Stage {nodeData.StageNumber} - {nodeDefinition.DisplayName}");
        
        // 전투 진입
        testLogic.ChangeEnemy(enemyData, restartBattle: true);
    }

    public IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesBeforeReward())
            FullHealLivingAllies();

        rewardSelectionCompleted = false;
        selectedRewardData = null;

        List<RewardData> rewardOptions = GenerateRandomRewardOptions(nodeDefinition, nodeData.StageNumber);
        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();

        UpdateDebugText($"Stage {nodeData.StageNumber} - {nodeDefinition.DisplayName}");

        if (popupManager != null && popupManager.IsReady && rewardOptions.Count > 0)
        {
            popupManager.ShowRewardPopup(
                rewardOptions,
                HandleRewardSelected,
                nodeDefinition.ResolvePopupTitle(),
                nodeDefinition.ResolvePopupMessage());

            yield return new WaitUntil(() => rewardSelectionCompleted);
        }
        else
        {
            if (rewardOptions.Count == 0)
            {
                Debug.LogWarning($"[StageManager] No rewards are configured for stage {nodeData.StageNumber}.");
            }
            else
            {
                Debug.LogWarning("[StageManager] Reward UI is not ready, so the first reward will be applied automatically.");
                ApplyReward(rewardOptions[0]);
            }
            rewardSelectionCompleted = true;
        }

        yield return new WaitForSeconds(0.75f);
        CompleteCurrentNode();
    }

    public IEnumerator ExecuteShopNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        ShopPoolData shopPool = nodeDefinition.ResolveShopPool(this, nodeData.StageNumber);
        ShopNodeState shopState = GetOrInitializeShopState(nodeDefinition, nodeData, shopPool);
        List<ShopOfferData> shopOptions = BuildShopOptionsFromState(shopState, shopPool);
        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
        string popupTitle = nodeDefinition.ResolvePopupTitle();
        string popupMessage = nodeDefinition.ResolvePopupMessage();
        bool shopClosed = false;

        Debug.Log($"[StageManager] Entering shop on stage {nodeData.StageNumber} with {GetCurrentGold()} gold.");
        UpdateDebugText($"Stage {nodeData.StageNumber} - {nodeDefinition.DisplayName}");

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
        CompleteCurrentNode();
    }

    #endregion

    #region Rewards Logic

    public RewardPoolData ResolveRewardPool(int stage)
    {
        RewardPoolData tablePool = rewardStageTable != null ? rewardStageTable.GetPoolForStage(stage) : null;
        RewardPoolData resolvedPool = tablePool != null ? tablePool : fallbackRewardPool;

        if (resolvedPool == null)
            Debug.LogWarning($"[StageManager] No RewardPoolData is assigned for stage {stage}.");

        return resolvedPool;
    }

    public ShopPoolData ResolveShopPool(int stage)
    {
        if (fallbackShopPool == null)
            Debug.LogWarning($"[StageManager] No ShopPoolData is assigned for stage {stage}.");

        return fallbackShopPool;
    }

    private List<RewardData> GenerateRandomRewardOptions(StageNodeDefinition nodeDefinition, int stage)
    {
        RewardPoolData rewardPool = nodeDefinition.ResolveRewardPool(this, stage);
        List<RewardData> selectedOptions = new List<RewardData>();

        if (rewardPool == null)
            return selectedOptions;

        List<RewardData> candidateRewards = new List<RewardData>();
        if (rewardPool.rewards != null)
        {
            foreach (RewardData rewardData in rewardPool.rewards)
            {
                if (rewardData != null)
                    candidateRewards.Add(rewardData);
            }
        }

        int drawCount = rewardPool.drawCount > 0 ? rewardPool.drawCount : 3;
        int selectCount = Mathf.Min(drawCount, candidateRewards.Count);

        for (int i = 0; i < selectCount; i++)
        {
            int randomIndex = Random.Range(0, candidateRewards.Count);
            selectedOptions.Add(candidateRewards[randomIndex]);
            candidateRewards.RemoveAt(randomIndex);
        }

        return selectedOptions;
    }

    private List<ShopOfferData> GenerateRandomShopOptions(StageNodeDefinition nodeDefinition, int stage)
    {
        ShopPoolData shopPool = nodeDefinition.ResolveShopPool(this, stage);
        List<ShopOfferData> selectedOptions = new List<ShopOfferData>();

        if (shopPool == null)
            return selectedOptions;

        List<ShopOfferData> candidateOffers = new List<ShopOfferData>();
        if (shopPool.offers != null)
        {
            foreach (ShopOfferData shopOffer in shopPool.offers)
            {
                if (shopOffer != null && shopOffer.Reward != null)
                    candidateOffers.Add(shopOffer);
            }
        }

        int drawCount = shopPool.drawCount > 0 ? shopPool.drawCount : 3;
        int selectCount = Mathf.Min(drawCount, candidateOffers.Count);

        for (int i = 0; i < selectCount; i++)
        {
            int randomIndex = Random.Range(0, candidateOffers.Count);
            selectedOptions.Add(candidateOffers[randomIndex]);
            candidateOffers.RemoveAt(randomIndex);
        }

        return selectedOptions;
    }

    private void HandleRewardSelected(RewardData rewardData)
    {
        if (rewardSelectionCompleted || rewardData == null)
            return;

        selectedRewardData = rewardData;
        RewardApplicationResult result = ApplyReward(rewardData);
        if (!result.CanApply)
        {
            Debug.LogWarning($"[StageManager] Reward could not be applied: {result.failureReason}");
            return;
        }

        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
        if (popupManager != null)
            popupManager.HideRewardPopup();

        rewardSelectionCompleted = true;
    }

    private RewardApplicationResult CanApplyReward(RewardData rewardData)
    {
        if (rewardData == null)
            return RewardApplicationResult.Failure("Reward data is missing.");

        if (rewardData.rewardType == RewardType.ResourcePlaceholder)
            return RewardApplicationResult.Success();

        List<Unit> allies = GetAliveAllies();
        if (allies.Count == 0)
            return RewardApplicationResult.Failure("No living allies available.");

        return RewardApplicationResult.Success();
    }

    private RewardApplicationResult ApplyReward(RewardData rewardData)
    {
        RewardApplicationResult validation = CanApplyReward(rewardData);
        if (!validation.CanApply)
            return validation;

        List<Unit> allies = GetAliveAllies();

        switch (rewardData.rewardType)
        {
            case RewardType.IncreaseMaxHpAll:
                foreach (Unit ally in allies) ally.IncreaseMaxHp(rewardData.amount);
                break;
            case RewardType.IncreaseAttackAll:
                foreach (Unit ally in allies) ally.IncreaseAttackPower(rewardData.amount);
                break;
            case RewardType.IncreaseDefenseAll:
                foreach (Unit ally in allies) ally.IncreaseDefensePower(rewardData.amount);
                break;
            case RewardType.IncreaseSpeedAll:
                foreach (Unit ally in allies) ally.IncreaseSpeed(rewardData.amount);
                break;
            case RewardType.RandomAllyBonus:
                Unit randomAlly = allies[Random.Range(0, allies.Count)];
                randomAlly.IncreaseAttackPower(rewardData.amount);
                randomAlly.Heal(rewardData.secondaryAmount);
                break;
            case RewardType.NextBattleShieldAll:
                foreach (Unit ally in allies) ally.AddPendingBattleShield(rewardData.amount);
                break;
            case RewardType.ResourcePlaceholder:
                break;
        }

        Debug.Log($"[StageManager] Reward applied: {rewardData.DisplayTitle}");
        UpdateDebugText($"{rewardData.DisplayTitle} applied!");
        return RewardApplicationResult.Success($"{rewardData.DisplayTitle} applied.");
    }

    private ShopNodeState GetOrInitializeShopState(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData, ShopPoolData shopPool)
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
            if (shopOffer != null && string.Equals(shopOffer.OfferId, offerId, System.StringComparison.Ordinal))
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

        return CanApplyReward(shopOffer.Reward).CanApply;
    }

    private bool TryPurchaseShopOffer(ShopNodeState shopState, ShopOfferData shopOffer)
    {
        if (!CanPurchaseShopOffer(shopState, shopOffer))
            return false;

        RewardApplicationResult validation = CanApplyReward(shopOffer.Reward);
        if (!validation.CanApply)
        {
            Debug.LogWarning($"[StageManager] Purchase blocked for [{shopOffer.DisplayTitle}]: {validation.failureReason}");
            return false;
        }

        if (!RunEconomyManager.Instance.TrySpendGold(shopOffer.BaseCost))
            return false;

        RewardApplicationResult applyResult = ApplyReward(shopOffer.Reward);
        if (!applyResult.CanApply)
        {
            RunEconomyManager.Instance.AddGold(shopOffer.BaseCost);
            Debug.LogWarning($"[StageManager] Purchase rolled back for [{shopOffer.DisplayTitle}]: {applyResult.failureReason}");
            return false;
        }

        UpdateShopStateAfterPurchase(shopState, shopOffer);
        UpdateDebugText($"Purchased {shopOffer.DisplayTitle} for {shopOffer.BaseCost} gold. Gold left: {GetCurrentGold()}");
        return true;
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

    #endregion

    #region Battle/Ally Helpers

    public void FullHealLivingAllies()
    {
        foreach (Unit ally in GetAliveAllies())
            ally.FullHeal();
    }

    public void ResetAlliesForNextBattle()
    {
        BattleManager testLogic = BattleManager.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ResetCombatStateForNewBattle();
        }
    }

    public void PrepareAlliesForBattleStart()
    {
        BattleManager testLogic = BattleManager.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return;

        foreach (Unit ally in testLogic.field.allies) // ally를 순회
        {
            if (ally != null && !ally.isDead)
                ally.ApplyPendingBattleStartEffects();
        }
    }

    private List<Unit> GetAliveAllies()
    {
        List<Unit> allies = new List<Unit>();
        BattleManager testLogic = BattleManager.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return allies;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                allies.Add(ally);
        }

        return allies;
    }

    public void UpdateDebugText(string message)
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.UpdateDebugText(message);
    }

    #endregion
}
