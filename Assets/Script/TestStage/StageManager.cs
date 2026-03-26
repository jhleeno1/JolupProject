using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임의 전체적인 흐름(스테이지 진행, 맵 갱신, 전투/보상 전환)을 제어합니다.
/// </summary>
public class StageManager : Singleton<StageManager>
{
    [Header("진행 정보")]
    public int currentStage = 1;

    [Header("스테이지 적 데이터")]
    [Tooltip("현재는 단일 적 데이터만 사용하며, 이후 층별 적 테이블로 확장할 수 있습니다.")]
    public UnitData stageEnemyData;

    [Header("보상 UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;
    [SerializeField] private RewardPoolData fallbackRewardPool;

    private bool rewardSelectionCompleted;
    private RewardData selectedRewardData;

    // 스테이지 클리어 등의 처리가 완료되었을 때 호출되는 이벤트
    public event System.Action OnStageFinished;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(currentStage);

        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(currentStage);
    }

    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");
        TestLogic.Instance.UpdateDebugText($"Stage {currentStage} Cleared!");
        
        // 스테이지 완료 시 이벤트 발동
        OnStageFinished?.Invoke();

        StartCoroutine(NextStageRoutine());
    }

    public void GameOver()
    {
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText("Player Dead. Game Over!");
    }

    private IEnumerator NextStageRoutine()
    {
        yield return new WaitForSeconds(1.5f);

        currentStage++;
        Debug.Log($"[StageManager] Moving to Stage {currentStage}...");

        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"Entering Stage {currentStage}...");

        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(currentStage);

        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(currentStage);

        ResetAlliesForNextBattle();

        if (currentStage % 10 == 0)
            yield return StartCoroutine(RewardStageRoutine());
        else
            StartNormalBattle();
    }

    private void StartNormalBattle()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic instance was not found.");
            return;
        }

        PrepareAlliesForBattleStart();

        if (stageEnemyData != null)
        {
            testLogic.ChangeEnemy(stageEnemyData, restartBattle: true);
        }
        else
        {
            Debug.LogWarning("[StageManager] stageEnemyData is not assigned, so the next battle could not start.");
        }
    }

    private IEnumerator RewardStageRoutine()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic instance was not found, so reward stage is skipped.");
            yield break;
        }

        foreach (Unit ally in GetAliveAllies())
            ally.FullHeal();

        Debug.Log($"[StageManager] Entered reward stage at floor {currentStage}.");
        testLogic.UpdateDebugText($"Stage {currentStage} - Rest and reward selection!");

        rewardSelectionCompleted = false;
        selectedRewardData = null;

        List<RewardData> rewardOptions = GenerateRandomRewardOptionsForStage(currentStage);
        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();

        if (popupManager != null && popupManager.IsReady && rewardOptions.Count > 0)
        {
            popupManager.ShowRewardPopup(rewardOptions, HandleRewardSelected);
            yield return new WaitUntil(() => rewardSelectionCompleted);
        }
        else
        {
            if (rewardOptions.Count == 0)
            {
                Debug.LogWarning($"[StageManager] No rewards are configured for stage {currentStage}. Reward selection is skipped.");
            }
            else
            {
                Debug.LogWarning("[StageManager] Reward UI is not ready, so the first reward will be applied automatically.");
                ApplyReward(rewardOptions[0]);
            }

            rewardSelectionCompleted = true;
        }

        Debug.Log("[StageManager] Reward selection completed.");
        testLogic.UpdateDebugText("Reward applied. Preparing next battle.");
        yield return new WaitForSeconds(1.0f);

        currentStage++;

        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(currentStage);

        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(currentStage);

        StartNormalBattle();
    }

    private void HandleRewardSelected(RewardData rewardData)
    {
        if (rewardSelectionCompleted || rewardData == null)
            return;

        selectedRewardData = rewardData;
        ApplyReward(rewardData);

        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
        if (popupManager != null)
            popupManager.HideRewardPopup();

        rewardSelectionCompleted = true;
    }

    private void ApplyReward(RewardData rewardData)
    {
        if (rewardData == null)
        {
            Debug.LogWarning("[StageManager] Selected reward data is null.");
            return;
        }

        List<Unit> allies = GetAliveAllies();
        if (allies.Count == 0)
        {
            Debug.LogWarning("[StageManager] No living allies are available to receive the reward.");
            return;
        }

        switch (rewardData.rewardType)
        {
            case RewardType.IncreaseMaxHpAll:
                foreach (Unit ally in allies)
                    ally.IncreaseMaxHp(rewardData.amount);
                break;

            case RewardType.IncreaseAttackAll:
                foreach (Unit ally in allies)
                    ally.IncreaseAttackPower(rewardData.amount);
                break;

            case RewardType.IncreaseDefenseAll:
                foreach (Unit ally in allies)
                    ally.IncreaseDefensePower(rewardData.amount);
                break;

            case RewardType.IncreaseSpeedAll:
                foreach (Unit ally in allies)
                    ally.IncreaseSpeed(rewardData.amount);
                break;

            case RewardType.RandomAllyBonus:
                Unit randomAlly = allies[Random.Range(0, allies.Count)];
                randomAlly.IncreaseAttackPower(rewardData.amount);
                randomAlly.Heal(rewardData.secondaryAmount);
                Debug.Log($"[StageManager] Random ally bonus applied to {randomAlly.unitName}.");
                break;

            case RewardType.NextBattleShieldAll:
                foreach (Unit ally in allies)
                    ally.AddPendingBattleShield(rewardData.amount);
                break;

            case RewardType.ResourcePlaceholder:
                Debug.Log($"[StageManager] Resource reward placeholder: {rewardData.amount} / {rewardData.resourceKey}");
                break;
        }

        Debug.Log($"[StageManager] Reward applied: {rewardData.DisplayTitle}");
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"{rewardData.DisplayTitle} applied!");
    }

    private List<RewardData> GenerateRandomRewardOptionsForStage(int stage)
    {
        RewardPoolData rewardPool = ResolveRewardPool(stage);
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

    private RewardPoolData ResolveRewardPool(int stage)
    {
        RewardPoolData tablePool = rewardStageTable != null ? rewardStageTable.GetPoolForStage(stage) : null;
        RewardPoolData resolvedPool = tablePool != null ? tablePool : fallbackRewardPool;

        if (resolvedPool == null)
            Debug.LogWarning($"[StageManager] No RewardPoolData is assigned for stage {stage}.");

        return resolvedPool;
    }

    private List<Unit> GetAliveAllies()
    {
        List<Unit> allies = new List<Unit>();
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return allies;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                allies.Add(ally);
        }

        return allies;
    }

    private void ResetAlliesForNextBattle()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ResetCombatStateForNewBattle();
        }
    }

    private void PrepareAlliesForBattleStart()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ApplyPendingBattleStartEffects();
        }
    }
}
