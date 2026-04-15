using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageRewardFlowManager
{
    private readonly Func<RewardUIManager> resolveRewardUIManager;
    private readonly Func<RewardData, RewardApplicationResult> applyReward;
    private readonly Func<StageNodeDefinition, int, List<RewardData>> generateRewardOptions;
    private readonly System.Action fullHealLivingAllies;
    private readonly System.Action<string> updateDebugText;
    private readonly System.Action completeCurrentNode;

    private bool rewardSelectionCompleted;

    public StageRewardFlowManager(
        Func<RewardUIManager> resolveRewardUIManager,
        Func<RewardData, RewardApplicationResult> applyReward,
        Func<StageNodeDefinition, int, List<RewardData>> generateRewardOptions,
        System.Action fullHealLivingAllies,
        System.Action<string> updateDebugText,
        System.Action completeCurrentNode)
    {
        this.resolveRewardUIManager = resolveRewardUIManager;
        this.applyReward = applyReward;
        this.generateRewardOptions = generateRewardOptions;
        this.fullHealLivingAllies = fullHealLivingAllies;
        this.updateDebugText = updateDebugText;
        this.completeCurrentNode = completeCurrentNode;
    }

    public bool IsRewardSelectionCompleted => rewardSelectionCompleted;

    public IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesBeforeReward())
            fullHealLivingAllies();

        rewardSelectionCompleted = false;

        List<RewardData> rewardOptions = generateRewardOptions(nodeDefinition, nodeData.StageNumber);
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
                Debug.LogWarning("[StageManager] Reward UI is not ready, so the first reward will be applied automatically.");
                applyReward(rewardOptions[0]);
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

        RewardApplicationResult result = applyReward(rewardData);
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
