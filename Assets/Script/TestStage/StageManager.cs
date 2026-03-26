using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스테이지 진행, 노드 판별, 전투/이벤트 진입을 제어합니다.
/// </summary>
public class StageManager : Singleton<StageManager>
{
    [Header("진행 정보")]
    public int currentStage = 1;

    [Header("기본 적 데이터")]
    [Tooltip("전용 풀을 비워 둔 경우 사용할 기본 적 데이터입니다.")]
    public UnitData stageEnemyData;

    [Header("Encounter Enemy Pools")]
    [SerializeField] private List<UnitData> normalBattleEnemyPool = new List<UnitData>();
    [SerializeField] private List<UnitData> eliteBattleEnemyPool = new List<UnitData>();
    [SerializeField] private List<UnitData> bossBattleEnemyPool = new List<UnitData>();

    [Header("Encounter Table")]
    [SerializeField] private List<WeightedEncounterEntry> randomEncounterTable = new List<WeightedEncounterEntry>
    {
        new WeightedEncounterEntry { encounterType = EncounterType.NormalBattle, weight = 60 },
        new WeightedEncounterEntry { encounterType = EncounterType.EliteBattle, weight = 15 },
        new WeightedEncounterEntry { encounterType = EncounterType.Rest, weight = 10 },
        new WeightedEncounterEntry { encounterType = EncounterType.Shop, weight = 5 },
        new WeightedEncounterEntry { encounterType = EncounterType.SpecialEvent, weight = 5 },
        new WeightedEncounterEntry { encounterType = EncounterType.RewardEvent, weight = 5 }
    };

    [Header("Node Settings")]
    [SerializeField] private float nodeTransitionDelay = 1.5f;
    [SerializeField] private float nonBattleNodeDelay = 1.0f;
    [SerializeField] private bool fullHealOnRestNode = true;

    [Header("보상 UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;
    [SerializeField] private RewardPoolData fallbackRewardPool;

    private bool rewardSelectionCompleted;
    private RewardData selectedRewardData;

    public StageNodeType CurrentStageNodeType { get; private set; } = StageNodeType.Unknown;
    public EncounterType CurrentEncounterType { get; private set; } = EncounterType.None;
    public bool IsCurrentBattleBoss => CurrentEncounterType == EncounterType.BossBattle;
    public bool IsCurrentBattleElite => CurrentEncounterType == EncounterType.EliteBattle;
    public string CurrentNodeDisplayName => GetEncounterDisplayName(CurrentEncounterType);

    public event System.Action OnStageFinished;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        RefreshStageContext(currentStage, rerollEncounter: true);
    }

    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"Stage {currentStage} Cleared!");

        OnStageFinished?.Invoke();
        StartCoroutine(NextStageRoutine());
    }

    public void GameOver()
    {
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText("Player Dead. Game Over!");
    }

    public StageNodeType GetStageNodeType(int stageNumber)
    {
        return StageProgressionUtility.GetStageNodeType(stageNumber);
    }

    private IEnumerator NextStageRoutine()
    {
        yield return new WaitForSeconds(nodeTransitionDelay);
        currentStage++;
        yield return StartCoroutine(EnterStageRoutine());
    }

    private IEnumerator EnterStageRoutine()
    {
        RefreshStageContext(currentStage, rerollEncounter: true);
        ResetAlliesForNextBattle();

        Debug.Log($"[StageManager] Entering stage {currentStage}. Node={CurrentStageNodeType}, Encounter={CurrentEncounterType}");
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"Stage {currentStage} - {CurrentNodeDisplayName}");

        switch (CurrentEncounterType)
        {
            case EncounterType.NormalBattle:
            case EncounterType.EliteBattle:
            case EncounterType.BossBattle:
                StartBattleEncounter(CurrentEncounterType);
                yield break;

            case EncounterType.Rest:
                yield return StartCoroutine(RestNodeRoutine());
                yield break;

            case EncounterType.Shop:
                yield return StartCoroutine(PlaceholderNodeRoutine("Shop", "Shop node entered. Placeholder flow."));
                yield break;

            case EncounterType.SpecialEvent:
                yield return StartCoroutine(PlaceholderNodeRoutine("Special Event", "Special event node entered. Placeholder flow."));
                yield break;

            case EncounterType.RewardEvent:
                yield return StartCoroutine(RewardNodeRoutine());
                yield break;

            default:
                Debug.LogWarning($"[StageManager] Unsupported encounter type {CurrentEncounterType} at stage {currentStage}. Falling back to normal battle.");
                CurrentEncounterType = EncounterType.NormalBattle;
                StartBattleEncounter(CurrentEncounterType);
                yield break;
        }
    }

    private void RefreshStageContext(int stageNumber, bool rerollEncounter)
    {
        CurrentStageNodeType = GetStageNodeType(stageNumber);

        if (rerollEncounter || CurrentEncounterType == EncounterType.None)
            CurrentEncounterType = ResolveEncounterType(stageNumber, CurrentStageNodeType);

        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(stageNumber);

        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(stageNumber, CurrentNodeDisplayName);
    }

    private EncounterType ResolveEncounterType(int stageNumber, StageNodeType nodeType)
    {
        switch (nodeType)
        {
            case StageNodeType.StartBattle:
                return EncounterType.NormalBattle;

            case StageNodeType.BossBattle:
                return EncounterType.BossBattle;

            case StageNodeType.OptionalReward:
                return EncounterType.RewardEvent;

            case StageNodeType.RandomEncounter:
                return StageProgressionUtility.RollEncounterType(randomEncounterTable);

            default:
                Debug.LogWarning($"[StageManager] Stage {stageNumber} resolved to Unknown node type. Falling back to normal battle.");
                return EncounterType.NormalBattle;
        }
    }

    private void StartBattleEncounter(EncounterType encounterType)
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic instance was not found.");
            return;
        }

        PrepareAlliesForBattleStart();

        string encounterLabel = GetEncounterDisplayName(encounterType);
        UnitData enemyData = ResolveEnemyDataForEncounter(encounterType);

        if (enemyData != null)
        {
            Debug.Log($"[StageManager] Starting {encounterLabel} at stage {currentStage}.");
            testLogic.UpdateDebugText($"Stage {currentStage} - {encounterLabel}");
            testLogic.ChangeEnemy(enemyData, restartBattle: true);
        }
        else
        {
            Debug.LogWarning($"[StageManager] No enemy data is assigned for {encounterLabel}, so the battle could not start.");
        }
    }

    private IEnumerator RewardNodeRoutine()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic instance was not found, so reward node is skipped.");
            yield break;
        }

        Debug.Log($"[StageManager] Entered reward node at floor {currentStage}.");
        testLogic.UpdateDebugText($"Stage {currentStage} - {CurrentNodeDisplayName}");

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
        testLogic.UpdateDebugText("Reward applied. Moving to next stage.");
        yield return new WaitForSeconds(nonBattleNodeDelay);
        yield return StartCoroutine(AdvanceFromNonBattleNodeRoutine());
    }

    private IEnumerator RestNodeRoutine()
    {
        Debug.Log($"[StageManager] Entered rest node at floor {currentStage}.");

        if (fullHealOnRestNode)
        {
            foreach (Unit ally in GetAliveAllies())
                ally.FullHeal();
        }

        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"Stage {currentStage} - Rest Node{(fullHealOnRestNode ? " (Full Heal)" : string.Empty)}");

        yield return new WaitForSeconds(nonBattleNodeDelay);
        yield return StartCoroutine(AdvanceFromNonBattleNodeRoutine());
    }

    private IEnumerator PlaceholderNodeRoutine(string nodeName, string debugMessage)
    {
        Debug.Log($"[StageManager] {nodeName} node placeholder entered at floor {currentStage}.");

        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"Stage {currentStage} - {debugMessage}");

        yield return new WaitForSeconds(nonBattleNodeDelay);
        yield return StartCoroutine(AdvanceFromNonBattleNodeRoutine());
    }

    private IEnumerator AdvanceFromNonBattleNodeRoutine()
    {
        currentStage++;
        yield return StartCoroutine(EnterStageRoutine());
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

    private UnitData ResolveEnemyDataForEncounter(EncounterType encounterType)
    {
        switch (encounterType)
        {
            case EncounterType.BossBattle:
                return ChooseEnemyFromPool(bossBattleEnemyPool, "Boss Battle") ?? stageEnemyData;

            case EncounterType.EliteBattle:
                return ChooseEnemyFromPool(eliteBattleEnemyPool, "Elite Battle")
                    ?? ChooseEnemyFromPool(normalBattleEnemyPool, "Normal Battle")
                    ?? stageEnemyData;

            case EncounterType.NormalBattle:
            default:
                return ChooseEnemyFromPool(normalBattleEnemyPool, "Normal Battle") ?? stageEnemyData;
        }
    }

    private UnitData ChooseEnemyFromPool(List<UnitData> pool, string poolLabel)
    {
        if (pool == null || pool.Count == 0)
            return null;

        List<UnitData> validEntries = new List<UnitData>();
        foreach (UnitData unitData in pool)
        {
            if (unitData != null)
                validEntries.Add(unitData);
        }

        if (validEntries.Count == 0)
        {
            Debug.LogWarning($"[StageManager] {poolLabel} enemy pool only contains null entries.");
            return null;
        }

        return validEntries[Random.Range(0, validEntries.Count)];
    }

    private string GetEncounterDisplayName(EncounterType encounterType)
    {
        switch (encounterType)
        {
            case EncounterType.NormalBattle:
                return CurrentStageNodeType == StageNodeType.StartBattle ? "Start Battle" : "Battle";

            case EncounterType.EliteBattle:
                return "Elite Battle";

            case EncounterType.BossBattle:
                return "Boss Battle";

            case EncounterType.Rest:
                return "Rest";

            case EncounterType.Shop:
                return "Shop";

            case EncounterType.SpecialEvent:
                return "Special Event";

            case EncounterType.RewardEvent:
                return CurrentStageNodeType == StageNodeType.OptionalReward ? "Post-Boss Reward" : "Reward Event";

            default:
                return "Unknown Node";
        }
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
