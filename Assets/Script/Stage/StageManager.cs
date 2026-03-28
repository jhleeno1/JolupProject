using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class StageManager : Singleton<StageManager>
{
    public const int StartStageNumber = 1;
    public const int FinalBossStageNumber = 9;

    [Header("Progress")]
    [Min(StartStageNumber)] public int currentStage = StartStageNumber;

    [Header("Fallback Battle Data")]
    [Tooltip("Fallback enemy data used when a battle node does not provide its own enemy.")]
    public UnitData stageEnemyData;
    [SerializeField] private UnitData bossEnemyData;

    [Header("Stage Run Config")]
    [SerializeField] private StageRunConfiguration stageRunConfiguration;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int fixedSeed = 12345;

    [Header("Reward UI")]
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

    public UnitData DefaultBattleEnemyData => stageEnemyData != null ? stageEnemyData : (BattleManager.Instance != null ? BattleManager.Instance.enemyUnit : null);
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;
    public IReadOnlyList<StageNodeRuntimeData> GeneratedStageNodes => generatedStageNodes;
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;
    public int GeneratedSeed => generatedSeed;

    public event System.Action OnStageFinished;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;
    public event System.Action<IReadOnlyList<StageNodeRuntimeData>> OnStageRouteGenerated;

    protected override void Awake()
    {
        base.Awake();
    }

    public void InitializeNewRun()
    {
        Debug.Log("[StageManager] 새 게임: 맵을 처음부터 생성합니다.");
        currentStage = StartStageNumber;
        BuildStageRun();
        EnterStage(currentStage);
    }

    public void InitializeFromLoad(int loadStageNumber, int seed, List<StageNodeRuntimeData> loadedNodes)
    {
        Debug.Log($"[StageManager] 세이브 파일 로드: Stage {loadStageNumber} 복구중...");
        
        currentStage = loadStageNumber;
        
        // 런타임에 날아간 Definition 복구를 위해, 저장된 시드로 맵 루트를 아예 똑같이 재현하여 구축합니다.
        fixedSeed = seed;
        bool prevRandom = useRandomSeed;
        useRandomSeed = false; 

        BuildStageRun();

        useRandomSeed = prevRandom; // 원래 상태로 되돌림

        // 세이브된 노드로 재진입 (EnterStage 내부에서 BattleManager/UI 등을 갱신함)
        EnterStage(currentStage);
    }

    public void StageClear()
    {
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
        OnStageFinished?.Invoke();
        StartCoroutine(NextStageRoutine());
    }

    public void GameOver()
    {
        UpdateDebugText("Player Dead. Game Over!");
    }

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

        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.UpdateStageText(nodeData);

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

    private void UpdateDebugText(string message)
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.UpdateDebugText(message);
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
            ApplySerializedField(runtimeStartNodeDefinition, "enterMessage", "Run started.");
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
            ApplySerializedField(runtimeShopNodeDefinition, "popupTitle", "Shop");
            ApplySerializedField(runtimeShopNodeDefinition, "popupMessage", "Choose one shop reward.");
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
            ApplySerializedField(runtimeUpgradeNodeDefinition, "popupTitle", "Upgrade");
            ApplySerializedField(runtimeUpgradeNodeDefinition, "popupMessage", "Choose one upgrade reward.");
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
            ApplySerializedField(runtimeRewardNodeDefinition, "popupTitle", "Reward");
            ApplySerializedField(runtimeRewardNodeDefinition, "popupMessage", "Choose one reward.");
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
            ApplySerializedField(runtimeRestNodeDefinition, "enterMessage", "Rest node entered. Allies recovered.");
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
            ApplySerializedField(runtimeSpecialEventNodeDefinition, "popupTitle", "Special Event");
            ApplySerializedField(runtimeSpecialEventNodeDefinition, "popupMessage", "Choose one special event reward.");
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
