using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

<<<<<<< Updated upstream
/// <summary>
/// 스테이지 진행, 노드 판별, 전투/이벤트 진입을 제어합니다.
/// </summary>
=======
>>>>>>> Stashed changes
public class StageManager : Singleton<StageManager>
{
    public const int StartStageNumber = 1;
    public const int FinalBossStageNumber = 9;

<<<<<<< Updated upstream
    [Header("기본 적 데이터")]
    [Tooltip("전용 풀을 비워 둔 경우 사용할 기본 적 데이터입니다.")]
=======
    [Header("Progress")]
    [Min(StartStageNumber)] public int currentStage = StartStageNumber;

    [Header("Fallback Battle Data")]
    [Tooltip("기본 전투 노드가 사용할 적 데이터입니다.")]
>>>>>>> Stashed changes
    public UnitData stageEnemyData;
    [SerializeField] private UnitData bossEnemyData;

<<<<<<< Updated upstream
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
=======
    [Header("Stage Run Config")]
    [SerializeField] private StageRunConfiguration stageRunConfiguration;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int fixedSeed = 12345;

    [Header("Reward UI")]
>>>>>>> Stashed changes
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;
    [SerializeField] private RewardPoolData fallbackRewardPool;

    private readonly List<StageNodeRuntimeData> generatedStageNodes = new List<StageNodeRuntimeData>();

    private bool rewardSelectionCompleted;
    private bool nodeCompletionScheduled;
    private RewardData selectedRewardData;
    private StageNodeRuntimeData currentNodeData;
    private int generatedSeed;

    private AutoAdvanceStageNodeBehaviour runtimeAutoAdvanceBehaviour;
    private BattleStageNodeBehaviour runtimeBattleBehaviour;
    private RewardSelectionStageNodeBehaviour runtimeRewardBehaviour;
    private SimpleStageNodeDefinition runtimeStartNodeDefinition;
    private BattleStageNodeDefinition runtimeBattleNodeDefinition;
    private BattleStageNodeDefinition runtimeEliteBattleNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeShopNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeUpgradeNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeRewardNodeDefinition;
    private SimpleStageNodeDefinition runtimeRestNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeSpecialEventNodeDefinition;
    private BattleStageNodeDefinition runtimeBossNodeDefinition;

    public UnitData DefaultBattleEnemyData => stageEnemyData != null ? stageEnemyData : (TestLogic.Instance != null ? TestLogic.Instance.enemyUnit : null);
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;
    public IReadOnlyList<StageNodeRuntimeData> GeneratedStageNodes => generatedStageNodes;
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;
    public int GeneratedSeed => generatedSeed;

<<<<<<< Updated upstream
    public StageNodeType CurrentStageNodeType { get; private set; } = StageNodeType.Unknown;
    public EncounterType CurrentEncounterType { get; private set; } = EncounterType.None;
    public bool IsCurrentBattleBoss => CurrentEncounterType == EncounterType.BossBattle;
    public bool IsCurrentBattleElite => CurrentEncounterType == EncounterType.EliteBattle;
    public string CurrentNodeDisplayName => GetEncounterDisplayName(CurrentEncounterType);

=======
>>>>>>> Stashed changes
    public event System.Action OnStageFinished;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;
    public event System.Action<IReadOnlyList<StageNodeRuntimeData>> OnStageRouteGenerated;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
<<<<<<< Updated upstream
        RefreshStageContext(currentStage, rerollEncounter: true);
=======
        InitializeRun();
    }

    public void InitializeRun()
    {
        currentStage = StartStageNumber;
        BuildStageRun();
        EnterStage(currentStage);
>>>>>>> Stashed changes
    }

    public void StageClear()
    {
<<<<<<< Updated upstream
        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"Stage {currentStage} Cleared!");

=======
        Debug.Log($"[StageManager] Stage {currentStage} battle cleared.");
        UpdateDebugText($"Stage {currentStage} Cleared!");

        if (currentNodeData != null && currentNodeData.Definition != null && currentNodeData.Definition.CompletesOnBattleClear)
            CompleteCurrentNode();
    }

    public void CompleteCurrentNode()
    {
        if (currentNodeData == null || currentNodeData.IsCompleted || nodeCompletionScheduled)
            return;

        nodeCompletionScheduled = true;
        currentNodeData.MarkCompleted();
>>>>>>> Stashed changes
        OnStageFinished?.Invoke();
        StartCoroutine(NextStageRoutine());
    }

    public void GameOver()
    {
        UpdateDebugText("Player Dead. Game Over!");
    }

<<<<<<< Updated upstream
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
=======
    public IEnumerator ExecuteAutoAdvanceNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesOnEnter())
            FullHealLivingAllies();

        UpdateDebugText(nodeDefinition.ResolveEnterMessage(nodeData));
        yield return new WaitForSeconds(Mathf.Max(0f, nodeDefinition.ResolveAutoAdvanceDelay()));
        CompleteCurrentNode();
    }

    public IEnumerator ExecuteBattleNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
>>>>>>> Stashed changes
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic instance was not found.");
<<<<<<< Updated upstream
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
=======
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
        testLogic.ChangeEnemy(enemyData, restartBattle: true);
    }

    public IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesBeforeReward())
            FullHealLivingAllies();
>>>>>>> Stashed changes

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

<<<<<<< Updated upstream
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
=======
        yield return new WaitForSeconds(0.75f);
        CompleteCurrentNode();
    }

    public RewardPoolData ResolveRewardPool(int stage)
    {
        RewardPoolData tablePool = rewardStageTable != null ? rewardStageTable.GetPoolForStage(stage) : null;
        RewardPoolData resolvedPool = tablePool != null ? tablePool : fallbackRewardPool;

        if (resolvedPool == null)
            Debug.LogWarning($"[StageManager] No RewardPoolData is assigned for stage {stage}.");

        return resolvedPool;
    }

    public void FullHealLivingAllies()
    {
        foreach (Unit ally in GetAliveAllies())
            ally.FullHeal();
    }

    public void ResetAlliesForNextBattle()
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

    public void PrepareAlliesForBattleStart()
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

    private void BuildStageRun()
    {
        generatedStageNodes.Clear();
        generatedSeed = useRandomSeed ? System.Environment.TickCount : fixedSeed;

        Random.State previousState = Random.state;
        Random.InitState(generatedSeed);

        generatedStageNodes.Add(CreateNodeData(StartStageNumber, ResolveStartNodeDefinition()));

        for (int stageNumber = StartStageNumber + 1; stageNumber < FinalBossStageNumber; stageNumber++)
            generatedStageNodes.Add(CreateNodeData(stageNumber, ResolveMiddleNodeDefinition(stageNumber)));

        generatedStageNodes.Add(CreateNodeData(FinalBossStageNumber, ResolveBossNodeDefinition()));

        Random.state = previousState;
        OnStageRouteGenerated?.Invoke(generatedStageNodes);
    }

    private StageNodeRuntimeData CreateNodeData(int stageNumber, StageNodeDefinition definition)
    {
        return new StageNodeRuntimeData(stageNumber, definition);
    }

    private void EnterStage(int stageNumber)
    {
        StageNodeRuntimeData nodeData = FindNode(stageNumber);
        if (nodeData == null)
        {
            Debug.LogWarning($"[StageManager] Stage node for stage {stageNumber} was not found.");
            return;
        }

        currentStage = stageNumber;
        currentNodeData = nodeData;
        nodeCompletionScheduled = false;

        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(nodeData);

        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(nodeData);

        OnStageNodeEntered?.Invoke(nodeData);
        StartCoroutine(RunCurrentNode(nodeData));
    }

    private IEnumerator RunCurrentNode(StageNodeRuntimeData nodeData)
    {
        if (nodeData == null || nodeData.Definition == null)
        {
            CompleteCurrentNode();
            yield break;
        }

        Debug.Log($"[StageManager] Entering Stage {nodeData.StageNumber}: {nodeData.DisplayName} ({nodeData.NodeType})");
        yield return nodeData.Definition.Execute(this, nodeData);
    }

    private IEnumerator NextStageRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        int nextStage = currentStage + 1;
        if (nextStage > FinalBossStageNumber)
        {
            UpdateDebugText("All stages cleared!");
            Debug.Log("[StageManager] All stages cleared.");
            yield break;
        }

        EnterStage(nextStage);
    }

    private StageNodeRuntimeData FindNode(int stageNumber)
    {
        for (int i = 0; i < generatedStageNodes.Count; i++)
        {
            if (generatedStageNodes[i] != null && generatedStageNodes[i].StageNumber == stageNumber)
                return generatedStageNodes[i];
        }

        return null;
    }

    private StageNodeDefinition ResolveStartNodeDefinition()
    {
        if (stageRunConfiguration != null && stageRunConfiguration.startNode != null)
            return stageRunConfiguration.startNode;

        return GetRuntimeStartNodeDefinition();
    }

    private StageNodeDefinition ResolveBossNodeDefinition()
    {
        if (stageRunConfiguration != null && stageRunConfiguration.finalBossNode != null)
            return stageRunConfiguration.finalBossNode;

        return GetRuntimeBossNodeDefinition();
    }

    private StageNodeDefinition ResolveMiddleNodeDefinition(int stageNumber)
    {
        if (stageRunConfiguration != null && stageRunConfiguration.middleNodeTable != null)
        {
            StageNodeDefinition configuredNode = stageRunConfiguration.middleNodeTable.GetRandomNodeForStage(stageNumber);
            if (configuredNode != null)
                return configuredNode;
        }

        return GetFallbackRandomNodeDefinition(stageNumber);
    }

    private StageNodeDefinition GetFallbackRandomNodeDefinition(int stageNumber)
    {
        List<WeightedFallbackNode> candidates = new List<WeightedFallbackNode>
        {
            new WeightedFallbackNode(GetRuntimeBattleNodeDefinition(), 40),
            new WeightedFallbackNode(GetRuntimeShopNodeDefinition(), 10),
            new WeightedFallbackNode(GetRuntimeUpgradeNodeDefinition(), 15),
            new WeightedFallbackNode(GetRuntimeRewardNodeDefinition(), 15),
            new WeightedFallbackNode(GetRuntimeRestNodeDefinition(), 10),
            new WeightedFallbackNode(GetRuntimeEliteBattleNodeDefinition(), stageNumber >= 4 ? 7 : 0),
            new WeightedFallbackNode(GetRuntimeSpecialEventNodeDefinition(), 3)
        };

        int totalWeight = 0;
        for (int i = 0; i < candidates.Count; i++)
            totalWeight += Mathf.Max(0, candidates[i].Weight);

        if (totalWeight <= 0)
            return GetRuntimeBattleNodeDefinition();

        int roll = Random.Range(0, totalWeight);
        int accumulated = 0;

        for (int i = 0; i < candidates.Count; i++)
        {
            accumulated += Mathf.Max(0, candidates[i].Weight);
            if (roll < accumulated)
                return candidates[i].Definition;
        }

        return GetRuntimeBattleNodeDefinition();
>>>>>>> Stashed changes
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
        UpdateDebugText($"{rewardData.DisplayTitle} applied!");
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

<<<<<<< Updated upstream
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

=======
>>>>>>> Stashed changes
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

    private void UpdateDebugText(string message)
    {
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText(message);
    }

    private AutoAdvanceStageNodeBehaviour GetRuntimeAutoAdvanceBehaviour()
    {
        if (runtimeAutoAdvanceBehaviour == null)
            runtimeAutoAdvanceBehaviour = ScriptableObject.CreateInstance<AutoAdvanceStageNodeBehaviour>();

        return runtimeAutoAdvanceBehaviour;
    }

    private BattleStageNodeBehaviour GetRuntimeBattleBehaviour()
    {
        if (runtimeBattleBehaviour == null)
            runtimeBattleBehaviour = ScriptableObject.CreateInstance<BattleStageNodeBehaviour>();

        return runtimeBattleBehaviour;
    }

    private RewardSelectionStageNodeBehaviour GetRuntimeRewardBehaviour()
    {
        if (runtimeRewardBehaviour == null)
            runtimeRewardBehaviour = ScriptableObject.CreateInstance<RewardSelectionStageNodeBehaviour>();

        return runtimeRewardBehaviour;
    }

    private SimpleStageNodeDefinition GetRuntimeStartNodeDefinition()
    {
        if (runtimeStartNodeDefinition == null)
        {
            runtimeStartNodeDefinition = ScriptableObject.CreateInstance<SimpleStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeStartNodeDefinition, "start", "Start", StageNodeType.Start, GetRuntimeAutoAdvanceBehaviour(), false);
            ApplySerializedField(runtimeStartNodeDefinition, "enterMessage", "원정이 시작됩니다.");
            ApplySerializedField(runtimeStartNodeDefinition, "autoAdvanceDelay", 0.75f);
            ApplySerializedField(runtimeStartNodeDefinition, "fullHealAlliesOnEnter", true);
        }

        return runtimeStartNodeDefinition;
    }

    private BattleStageNodeDefinition GetRuntimeBattleNodeDefinition()
    {
        if (runtimeBattleNodeDefinition == null)
        {
            runtimeBattleNodeDefinition = ScriptableObject.CreateInstance<BattleStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeBattleNodeDefinition, "battle", "Battle", StageNodeType.Battle, GetRuntimeBattleBehaviour(), true);
        }

        return runtimeBattleNodeDefinition;
    }

    private BattleStageNodeDefinition GetRuntimeEliteBattleNodeDefinition()
    {
        if (runtimeEliteBattleNodeDefinition == null)
        {
            runtimeEliteBattleNodeDefinition = ScriptableObject.CreateInstance<BattleStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeEliteBattleNodeDefinition, "elite_battle", "Elite Battle", StageNodeType.EliteBattle, GetRuntimeBattleBehaviour(), true);
        }

        return runtimeEliteBattleNodeDefinition;
    }

    private RewardSelectionStageNodeDefinition GetRuntimeShopNodeDefinition()
    {
        if (runtimeShopNodeDefinition == null)
        {
            runtimeShopNodeDefinition = ScriptableObject.CreateInstance<RewardSelectionStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeShopNodeDefinition, "shop", "Shop", StageNodeType.Shop, GetRuntimeRewardBehaviour(), false);
            ApplySerializedField(runtimeShopNodeDefinition, "popupTitle", "상점");
            ApplySerializedField(runtimeShopNodeDefinition, "popupMessage", "상점에서 강화 효과 하나를 구매합니다.");
            ApplySerializedField(runtimeShopNodeDefinition, "fullHealAlliesBeforeReward", false);
        }

        return runtimeShopNodeDefinition;
    }

    private RewardSelectionStageNodeDefinition GetRuntimeUpgradeNodeDefinition()
    {
        if (runtimeUpgradeNodeDefinition == null)
        {
            runtimeUpgradeNodeDefinition = ScriptableObject.CreateInstance<RewardSelectionStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeUpgradeNodeDefinition, "upgrade", "Upgrade", StageNodeType.Upgrade, GetRuntimeRewardBehaviour(), false);
            ApplySerializedField(runtimeUpgradeNodeDefinition, "popupTitle", "강화");
            ApplySerializedField(runtimeUpgradeNodeDefinition, "popupMessage", "파티 강화 효과를 하나 선택합니다.");
            ApplySerializedField(runtimeUpgradeNodeDefinition, "fullHealAlliesBeforeReward", false);
        }

        return runtimeUpgradeNodeDefinition;
    }

    private RewardSelectionStageNodeDefinition GetRuntimeRewardNodeDefinition()
    {
        if (runtimeRewardNodeDefinition == null)
        {
            runtimeRewardNodeDefinition = ScriptableObject.CreateInstance<RewardSelectionStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeRewardNodeDefinition, "reward", "Reward", StageNodeType.Reward, GetRuntimeRewardBehaviour(), false);
            ApplySerializedField(runtimeRewardNodeDefinition, "popupTitle", "보상");
            ApplySerializedField(runtimeRewardNodeDefinition, "popupMessage", "전리품 중 하나를 선택합니다.");
            ApplySerializedField(runtimeRewardNodeDefinition, "fullHealAlliesBeforeReward", false);
        }

        return runtimeRewardNodeDefinition;
    }

    private SimpleStageNodeDefinition GetRuntimeRestNodeDefinition()
    {
        if (runtimeRestNodeDefinition == null)
        {
            runtimeRestNodeDefinition = ScriptableObject.CreateInstance<SimpleStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeRestNodeDefinition, "rest", "Rest", StageNodeType.Rest, GetRuntimeAutoAdvanceBehaviour(), false);
            ApplySerializedField(runtimeRestNodeDefinition, "enterMessage", "휴식 노드에서 체력을 회복합니다.");
            ApplySerializedField(runtimeRestNodeDefinition, "autoAdvanceDelay", 1f);
            ApplySerializedField(runtimeRestNodeDefinition, "fullHealAlliesOnEnter", true);
        }

        return runtimeRestNodeDefinition;
    }

    private RewardSelectionStageNodeDefinition GetRuntimeSpecialEventNodeDefinition()
    {
        if (runtimeSpecialEventNodeDefinition == null)
        {
            runtimeSpecialEventNodeDefinition = ScriptableObject.CreateInstance<RewardSelectionStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeSpecialEventNodeDefinition, "special_event", "Special Event", StageNodeType.SpecialEvent, GetRuntimeRewardBehaviour(), false);
            ApplySerializedField(runtimeSpecialEventNodeDefinition, "popupTitle", "특수 이벤트");
            ApplySerializedField(runtimeSpecialEventNodeDefinition, "popupMessage", "특수 이벤트 보상을 하나 선택합니다.");
            ApplySerializedField(runtimeSpecialEventNodeDefinition, "fullHealAlliesBeforeReward", false);
        }

        return runtimeSpecialEventNodeDefinition;
    }

    private BattleStageNodeDefinition GetRuntimeBossNodeDefinition()
    {
        if (runtimeBossNodeDefinition == null)
        {
            runtimeBossNodeDefinition = ScriptableObject.CreateInstance<BattleStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeBossNodeDefinition, "boss", "Boss", StageNodeType.Boss, GetRuntimeBattleBehaviour(), true);
        }

        return runtimeBossNodeDefinition;
    }

    private static void ApplyNodeDefinitionFields(StageNodeDefinition definition, string nodeId, string displayName, StageNodeType nodeType, StageNodeBehaviour behaviour, bool completesOnBattleClear)
    {
        ApplySerializedField(definition, "nodeId", nodeId);
        ApplySerializedField(definition, "displayName", displayName);
        ApplySerializedField(definition, "nodeType", nodeType);
        ApplySerializedField(definition, "behaviour", behaviour);
        ApplySerializedField(definition, "completesOnBattleClear", completesOnBattleClear);
    }

    private static void ApplySerializedField(object target, string fieldName, object value)
    {
        System.Type currentType = target.GetType();
        while (currentType != null)
        {
            FieldInfo fieldInfo = currentType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fieldInfo != null)
            {
                fieldInfo.SetValue(target, value);
                return;
            }

            currentType = currentType.BaseType;
        }
    }

    private readonly struct WeightedFallbackNode
    {
        public WeightedFallbackNode(StageNodeDefinition definition, int weight)
        {
            Definition = definition;
            Weight = weight;
        }

        public StageNodeDefinition Definition { get; }
        public int Weight { get; }
    }
}
