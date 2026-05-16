using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보상 노드 실행과 보상 적용 규칙을 담당하는 실행기입니다.
/// </summary>
public class StageRewardExecutor : IStageRewardExecutor
{
    /// <summary>
    /// 노드 정의가 보상 풀을 해석할 때 사용하는 실행 문맥입니다.
    /// </summary>
    private readonly IStageExecutionContext executionContext;

    /// <summary>
    /// 스테이지 번호별 보상 풀 테이블입니다.
    /// </summary>
    private readonly RewardStageTable rewardStageTable;

    /// <summary>
    /// 테이블에서 보상 풀을 찾을 수 있을 때 사용하는 기본 보상 풀입니다.
    /// </summary>
    private readonly RewardPoolData fallbackRewardPool;

    /// <summary>
    /// 생존 아군 목록을 반환하는 함수입니다.
    /// </summary>
    private readonly System.Func<List<Unit>> getAliveAllies;

    /// <summary>
    /// 생존 아군 전체 회복을 요청하는 함수입니다.
    /// </summary>
    private readonly System.Action fullHealLivingAllies;

    /// <summary>
    /// 보상 UI 매니저를 반환하는 함수입니다.
    /// </summary>
    private readonly System.Func<RewardUIManager> resolveRewardUIManager;

    /// <summary>
    /// 스테이지 진행 메시지를 갱신하는 함수입니다.
    /// </summary>
    private readonly System.Action<string> updateDebugText;

    /// <summary>
    /// 현재 노드 완료를 요청하는 함수입니다.
    /// </summary>
    private readonly System.Action completeCurrentNode;

    /// <summary>
    /// 현재 보상 선택 완료 여부입니다.
    /// </summary>
    private bool rewardSelectionCompleted;

    /// <summary>
    /// 보상 실행에 필요한 데이터와 외부 접근 함수를 주입받아 실행기를 생성합니다.
    /// </summary>
    public StageRewardExecutor(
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

    /// <summary>
    /// 현재 보상 선택 완료 여부를 반환합니다.
    /// </summary>
    public bool IsRewardSelectionCompleted => rewardSelectionCompleted;

    /// <summary>
    /// 스테이지 번호에 맞는 보상 풀을 반환합니다.
    /// </summary>
    public RewardPoolData ResolveRewardPool(int stage)
    {
        RewardPoolData tablePool = rewardStageTable != null ? rewardStageTable.GetPoolForStage(stage) : null;
        RewardPoolData resolvedPool = tablePool != null ? tablePool : fallbackRewardPool;

        if (resolvedPool == null)
            Debug.LogWarning($"[StageManager] No RewardPoolData is assigned for stage {stage}.");

        return resolvedPool;
    }

    /// <summary>
    /// 노드 정의와 스테이지 번호에 맞는 무작위 보상 후보를 생성합니다.
    /// </summary>
    public List<RewardData> GenerateRandomRewardOptions(StageNodeDefinition nodeDefinition, int stage)
    {
        RewardPoolData rewardPool = nodeDefinition.ResolveRewardPool(executionContext, stage);
        List<RewardData> selectedOptions = new List<RewardData>();
        if (rewardPool == null)
            return selectedOptions;

        List<WeightedRewardEntry> candidateRewards = BuildRewardCandidates(rewardPool);

        int drawCount = rewardPool.drawCount > 0 ? rewardPool.drawCount : 3;
        int selectCount = Mathf.Min(drawCount, candidateRewards.Count);
        for (int i = 0; i < selectCount; i++)
        {
            int randomIndex = WeightedRandomSelector.DrawIndex(candidateRewards, entry => entry.Weight);
            if (randomIndex < 0)
                break;

            RewardData selectedReward = candidateRewards[randomIndex].Reward;
            selectedOptions.Add(selectedReward);
            candidateRewards.RemoveAll(entry => entry == null || entry.Reward == selectedReward);
        }

        return selectedOptions;
    }

    private static List<WeightedRewardEntry> BuildRewardCandidates(RewardPoolData rewardPool)
    {
        List<WeightedRewardEntry> candidateRewards = new List<WeightedRewardEntry>();
        if (rewardPool == null)
            return candidateRewards;

        if (rewardPool.weightedRewards != null && rewardPool.weightedRewards.Count > 0)
        {
            foreach (WeightedRewardEntry entry in rewardPool.weightedRewards)
            {
                if (entry != null && entry.IsValid)
                    candidateRewards.Add(entry);
            }

            return candidateRewards;
        }

        if (rewardPool.rewards == null)
            return candidateRewards;

        foreach (RewardData rewardData in rewardPool.rewards)
        {
            if (rewardData != null)
                candidateRewards.Add(new WeightedRewardEntry(rewardData, 1));
        }

        return candidateRewards;
    }

    /// <summary>
    /// 보상 데이터가 현재 상태에 적용 가능한지 확인합니다.
    /// </summary>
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

    /// <summary>
    /// 보상 데이터를 현재 런 상태에 적용합니다.
    /// </summary>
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
                Unit randomAlly = allies[Random.Range(0, allies.Count)];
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

    /// <summary>
    /// 보상 선택 노드의 UI 표시와 선택 완료 흐름을 실행합니다.
    /// </summary>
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

    /// <summary>
    /// 선택된 보상을 적용하고 보상 UI를 닫습니다.
    /// </summary>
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
