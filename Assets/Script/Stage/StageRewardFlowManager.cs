using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageRewardFlowManager : IStageRewardExecutor
{
    private readonly IStageExecutionContext executionContext;
    private readonly RewardStageTable rewardStageTable;
    private readonly RewardPoolData fallbackRewardPool;
    private readonly System.Func<List<Unit>> getAliveAllies;
    private readonly System.Action fullHealLivingAllies;
    private readonly System.Func<RewardUIManager> resolveRewardUIManager;
    private readonly System.Action<string> updateDebugText;
    private readonly System.Action completeCurrentNode;

    private bool rewardSelectionCompleted;

    public StageRewardFlowManager(
        IStageExecutionContext executionContext,
        RewardStageTable rewardStageTable,
        RewardPoolData fallbackRewardPool,
        System.Func<List<Unit>> getAliveAllies,
        System.Action fullHealLivingAllies,
        System.Func<RewardUIManager> resolveRewardUIManager,
        System.Action<string> updateDebugText,
        System.Action completeCurrentNode)
    {
        this.executionContext = executionContext;
        this.rewardStageTable = rewardStageTable;
        this.fallbackRewardPool = fallbackRewardPool;
        this.getAliveAllies = getAliveAllies;
        this.fullHealLivingAllies = fullHealLivingAllies;
        this.resolveRewardUIManager = resolveRewardUIManager;
        this.updateDebugText = updateDebugText;
        this.completeCurrentNode = completeCurrentNode;
    }

    public bool IsRewardSelectionCompleted => rewardSelectionCompleted;

    public RewardPoolData ResolveRewardPool(int stage)
    {
        RewardPoolData tablePool = rewardStageTable != null ? rewardStageTable.GetPoolForStage(stage) : null;
        RewardPoolData resolvedPool = tablePool != null ? tablePool : fallbackRewardPool;

        if (resolvedPool == null)
            Debug.LogWarning($"[StageManager] No RewardPoolData is assigned for stage {stage}.");

        return resolvedPool;
    }

    public List<RewardData> GenerateRandomRewardOptions(StageNodeDefinition nodeDefinition, int stage)
    {
        RewardPoolData rewardPool = nodeDefinition.ResolveRewardPool(executionContext, stage);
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
            int randomIndex = UnityEngine.Random.Range(0, candidateRewards.Count);
            selectedOptions.Add(candidateRewards[randomIndex]);
            candidateRewards.RemoveAt(randomIndex);
        }

        return selectedOptions;
    }

    public RewardApplicationResult CanApplyReward(RewardData rewardData)
    {
        if (rewardData == null)
            return RewardApplicationResult.Failure("Reward data is missing.");

        if (rewardData.rewardType == RewardType.ResourcePlaceholder)
            return RewardApplicationResult.Success();

        if (rewardData.rewardType == RewardType.AddAction)
        {
            if (rewardData.actionReward == null)
                return RewardApplicationResult.Failure("Reward action is missing.");

            if (InventoryManager.Instance == null)
                return RewardApplicationResult.Failure("Inventory manager is missing.");

            string actionDataId = ActionDatabase.GetActionDataId(rewardData.actionReward);
            if (InventoryManager.Instance.FindByActionDataId(actionDataId) != null)
                return RewardApplicationResult.Failure("Action is already owned.");

            return RewardApplicationResult.Success();
        }

        List<Unit> allies = getAliveAllies != null ? getAliveAllies() : new List<Unit>();
        if (allies.Count == 0)
            return RewardApplicationResult.Failure("No living allies available.");

        return RewardApplicationResult.Success();
    }

    public RewardApplicationResult ApplyReward(RewardData rewardData)
    {
        RewardApplicationResult validation = CanApplyReward(rewardData);
        if (!validation.CanApply)
            return validation;

        List<Unit> allies = getAliveAllies != null ? getAliveAllies() : new List<Unit>();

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
                Unit randomAlly = allies[UnityEngine.Random.Range(0, allies.Count)];
                randomAlly.IncreaseAttackPower(rewardData.amount);
                randomAlly.Heal(rewardData.secondaryAmount);
                break;
            case RewardType.NextBattleShieldAll:
                foreach (Unit ally in allies) ally.AddPendingBattleShield(rewardData.amount);
                break;
            case RewardType.AddAction:
                InventoryManager.Instance.AddAction(rewardData.actionReward);
                break;
            case RewardType.ResourcePlaceholder:
                break;
        }

        updateDebugText($"{rewardData.DisplayTitle} applied!");
        return RewardApplicationResult.Success($"{rewardData.DisplayTitle} applied.");
    }

    public IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesBeforeReward())
            fullHealLivingAllies();

        rewardSelectionCompleted = false;

        List<RewardData> rewardOptions = GenerateRandomRewardOptions(nodeDefinition, nodeData.StageNumber);
        RewardUIManager popupManager = resolveRewardUIManager();

        updateDebugText($"Stage {nodeData.StageNumber} - {nodeDefinition.DisplayName}");

        if (popupManager != null && popupManager.IsReady && rewardOptions.Count > 0)
        {
            popupManager.ShowRewardPopup(
                rewardOptions,
                rewardData => TrySelectReward(rewardData),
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
                Debug.LogWarning("[StageManager] Reward UI is not ready, so the first applicable reward will be applied automatically.");

                bool appliedFallbackReward = false;
                for (int i = 0; i < rewardOptions.Count; i++)
                {
                    if (!TrySelectReward(rewardOptions[i]))
                        continue;

                    appliedFallbackReward = true;
                    break;
                }

                if (!appliedFallbackReward)
                    Debug.LogWarning("[StageManager] Reward UI is not ready and no reward could be applied automatically.");
            }

            rewardSelectionCompleted = true;
        }

        yield return new WaitForSeconds(0.75f);
        completeCurrentNode();
    }

    public bool TrySelectReward(RewardData rewardData)
    {
        if (rewardSelectionCompleted || rewardData == null)
            return false;

        RewardApplicationResult result = ApplyReward(rewardData);
        if (!result.CanApply)
        {
            Debug.LogWarning($"[StageManager] Reward could not be applied: {result.failureReason}");
            return false;
        }

        RewardUIManager popupManager = resolveRewardUIManager();
        if (popupManager != null)
            popupManager.HideRewardPopup();

        rewardSelectionCompleted = true;
        return true;
    }
}
