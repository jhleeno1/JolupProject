using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class StageRouteManager : Singleton<StageRouteManager>
{
    public const int StartStageNumber = 1;
    public const int FinalBossStageNumber = 9;

    /// <summary>
    /// 현재 설정된 StageRunConfiguration의 최종 스테이지 번호를 반환합니다.
    /// 미설정 시 기본값(FinalBossStageNumber)을 사용합니다.
    /// </summary>
    private int EffectiveFinalStageNumber =>
        stageRunConfiguration != null && stageRunConfiguration.finalStageNumber >= 2
            ? stageRunConfiguration.finalStageNumber
            : FinalBossStageNumber;

    [Header("Route Progress")]
    [Min(StartStageNumber)] public int currentStage = StartStageNumber;

    [Header("Stage Run Config")]
    [SerializeField] private StageRunConfiguration stageRunConfiguration;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int fixedSeed = 12345;

    private readonly List<StageNodeRuntimeData> generatedStageNodes = new List<StageNodeRuntimeData>();
    private int generatedSeed;
    private IStageRouteProvider routeProvider;

    private AutoAdvanceStageNodeBehaviour runtimeAutoAdvanceBehaviour;
    private BattleStageNodeBehaviour runtimeBattleBehaviour;
    private ShopStageNodeBehaviour runtimeShopBehaviour;
    private RewardSelectionStageNodeBehaviour runtimeRewardBehaviour;
    
    private SimpleStageNodeDefinition runtimeStartNodeDefinition;
    private BattleStageNodeDefinition runtimeBattleNodeDefinition;
    private BattleStageNodeDefinition runtimeEliteBattleNodeDefinition;
    private ShopStageNodeDefinition runtimeShopNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeUpgradeNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeRewardNodeDefinition;
    private SimpleStageNodeDefinition runtimeRestNodeDefinition;
    private RewardSelectionStageNodeDefinition runtimeSpecialEventNodeDefinition;
    private BattleStageNodeDefinition runtimeBossNodeDefinition;

    public IReadOnlyList<StageNodeRuntimeData> GeneratedStageNodes => generatedStageNodes;
    public int GeneratedSeed => generatedSeed;
    public StageRunConfiguration CurrentRunConfiguration => stageRunConfiguration;

    public event System.Action<IReadOnlyList<StageNodeRuntimeData>> OnStageRouteGenerated;
    public event System.Action OnRouteChanged;
    public event System.Action<StageNodeRuntimeData> OnCurrentNodeChanged;
    public event System.Action<StageNodeRuntimeData> OnNodeCompleted;
    public event System.Action OnRunCleared;

    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>
    /// 로비에서 맵을 선택했을 때, 해당 맵의 구성을 주입합니다.
    /// InitializeNewRun() 호출 전에 실행해야 합니다.
    /// </summary>
    public void SetRunConfiguration(StageRunConfiguration config)
    {
        stageRunConfiguration = config;
        Debug.Log($"[StageRouteManager] Run configuration set to: {(config != null ? config.name : "null")}");
    }

    public void InitializeNewRun()
    {
        Debug.Log("[StageRouteManager] 새 게임: 맵 뼈대를 처음부터 생성합니다.");
        currentStage = StartStageNumber;
        ResetRunState();
        BuildStageRun();
        EnterCurrentStageNode();
    }

    public void InitializeFromLoad(int loadStageNumber, int seed)
    {
        Debug.Log($"[StageRouteManager] 세이브 파일 로드: Stage {loadStageNumber} 루트 복구중...");
        currentStage = loadStageNumber;
        
        fixedSeed = seed;
        bool prevRandom = useRandomSeed;
        useRandomSeed = false; 

        BuildStageRun();

        useRandomSeed = prevRandom; 
        EnterCurrentStageNode();
    }

    private void ResetRunState()
    {
        if (RunEconomyManager.Instance != null)
            RunEconomyManager.Instance.ResetRun();

        if (RunShopStateRepository.Instance != null)
            RunShopStateRepository.Instance.ResetRun();
    }

    private void BuildStageRun()
    {
        generatedStageNodes.Clear();
        generatedSeed = useRandomSeed ? System.Environment.TickCount : fixedSeed;

        Random.State previousState = Random.state;
        Random.InitState(generatedSeed);

        routeProvider = StageRouteProviderFactory.Create(stageRunConfiguration);
        routeProvider.Initialize(new StageRunContext(stageRunConfiguration, generatedSeed, new ManagerDefinitionResolver(this)));
        SyncGeneratedNodesFromProvider();

        Random.state = previousState;
        OnStageRouteGenerated?.Invoke(generatedStageNodes);
        OnRouteChanged?.Invoke();
    }

    private StageNodeRuntimeData CreateNodeData(int stageNumber, StageNodeDefinition definition)
    {
        return new StageNodeRuntimeData(stageNumber, definition);
    }

    private void EnterCurrentStageNode()
    {
        StageNodeRuntimeData nodeData = routeProvider != null ? routeProvider.GetCurrentNode() : FindNode(currentStage);
        if (nodeData == null)
        {
            Debug.LogWarning($"[StageRouteManager] Stage node for stage {currentStage} was not found.");
            return;
        }

        currentStage = nodeData.StageNumber;

        // 맵 UI 및 진행 텍스트 등의 업데이트는 루트를 관리하는 이 매니저에서 호출하거나 이관됨
        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(nodeData);

        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.UpdateStageText(nodeData);

        OnCurrentNodeChanged?.Invoke(nodeData);

        // 실제 해당 노드의 실행(Execution)은 분리된 StageManager에게 넘김
        if (StageManager.Instance != null)
        {
            StageManager.Instance.ExecuteNode(nodeData);
        }
        else
        {
            Debug.LogWarning("[StageRouteManager] StageManager 인스턴스가 존재하지 않아 노드를 실행할 수 없습니다!");
        }
    }

    public void MoveToNextNode()
    {
        StartCoroutine(NextStageRoutine());
    }

    public StageNodeRuntimeData CurrentNode => routeProvider != null ? routeProvider.GetCurrentNode() : FindNode(currentStage);
    public bool IsRunCompleted => routeProvider != null && routeProvider.IsRunCompleted;

    public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes()
    {
        return routeProvider != null ? routeProvider.GetSelectableNextNodes() : System.Array.Empty<StageNodeRuntimeData>();
    }

    public void SelectNode(string nodeUid)
    {
        if (routeProvider == null || !routeProvider.CanSelectNode(nodeUid))
            return;

        routeProvider.SelectNode(nodeUid);
        EnterCurrentStageNode();
    }

    public void NotifyNodeCompleted(string nodeUid)
    {
        if (routeProvider == null)
        {
            MoveToNextNode();
            return;
        }

        StageNodeRuntimeData previousNode = routeProvider.GetCurrentNode();
        string previousUid = previousNode != null ? previousNode.NodeUid : string.Empty;

        routeProvider.NotifyNodeCompleted(nodeUid);
        SyncGeneratedNodesFromProvider();

        StageNodeRuntimeData completedNode = FindNode(nodeUid);
        if (completedNode != null)
            OnNodeCompleted?.Invoke(completedNode);

        if (routeProvider.IsRunCompleted)
        {
            Debug.Log("[StageRouteManager] All stages cleared. Route End!");
            OnRunCleared?.Invoke();
            return;
        }

        OnRouteChanged?.Invoke();

        StageNodeRuntimeData nextNode = routeProvider.GetCurrentNode();
        if (nextNode != null && nextNode.NodeUid != previousUid && !nextNode.IsCompleted)
            EnterCurrentStageNode();
    }

    private IEnumerator NextStageRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        if (routeProvider != null)
        {
            StageNodeRuntimeData currentNode = routeProvider.GetCurrentNode();
            if (currentNode != null)
                NotifyNodeCompleted(currentNode.NodeUid);
            yield break;
        }

        int nextStage = currentStage + 1;
        if (nextStage > EffectiveFinalStageNumber)
        {
            Debug.Log("[StageRouteManager] All stages cleared. Route End!");
            OnRunCleared?.Invoke();
            yield break;
        }

        currentStage = nextStage;
        EnterCurrentStageNode();
    }

    public StageNodeRuntimeData FindNode(int stageNumber)
    {
        for (int i = 0; i < generatedStageNodes.Count; i++)
        {
            if (generatedStageNodes[i] != null && generatedStageNodes[i].StageNumber == stageNumber)
                return generatedStageNodes[i];
        }
        return null;
    }

    public StageNodeRuntimeData FindNode(string nodeUid)
    {
        for (int i = 0; i < generatedStageNodes.Count; i++)
        {
            if (generatedStageNodes[i] != null && generatedStageNodes[i].NodeUid == nodeUid)
                return generatedStageNodes[i];
        }
        return null;
    }

    private void SyncGeneratedNodesFromProvider()
    {
        generatedStageNodes.Clear();
        if (routeProvider != null)
            generatedStageNodes.AddRange(routeProvider.GetAllNodes());
    }

    #region Fallback Node Resolution
    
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
            if (configuredNode != null) return configuredNode;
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
        foreach (var c in candidates) totalWeight += Mathf.Max(0, c.Weight);
        if (totalWeight <= 0) return GetRuntimeBattleNodeDefinition();

        int roll = Random.Range(0, totalWeight);
        int accumulated = 0;
        foreach (var c in candidates)
        {
            accumulated += Mathf.Max(0, c.Weight);
            if (roll < accumulated) return c.Definition;
        }
        return GetRuntimeBattleNodeDefinition();
    }

    // -------------------------------------------------------------
    // Runtime Behaviour / Definition Generators
    // -------------------------------------------------------------

    private AutoAdvanceStageNodeBehaviour GetRuntimeAutoAdvanceBehaviour()
    {
        if (runtimeAutoAdvanceBehaviour == null) runtimeAutoAdvanceBehaviour = ScriptableObject.CreateInstance<AutoAdvanceStageNodeBehaviour>();
        return runtimeAutoAdvanceBehaviour;
    }

    private BattleStageNodeBehaviour GetRuntimeBattleBehaviour()
    {
        if (runtimeBattleBehaviour == null) runtimeBattleBehaviour = ScriptableObject.CreateInstance<BattleStageNodeBehaviour>();
        return runtimeBattleBehaviour;
    }

    private RewardSelectionStageNodeBehaviour GetRuntimeRewardBehaviour()
    {
        if (runtimeRewardBehaviour == null) runtimeRewardBehaviour = ScriptableObject.CreateInstance<RewardSelectionStageNodeBehaviour>();
        return runtimeRewardBehaviour;
    }

    private ShopStageNodeBehaviour GetRuntimeShopBehaviour()
    {
        if (runtimeShopBehaviour == null) runtimeShopBehaviour = ScriptableObject.CreateInstance<ShopStageNodeBehaviour>();
        return runtimeShopBehaviour;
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

    private ShopStageNodeDefinition GetRuntimeShopNodeDefinition()
    {
        if (runtimeShopNodeDefinition == null)
        {
            runtimeShopNodeDefinition = ScriptableObject.CreateInstance<ShopStageNodeDefinition>();
            ApplyNodeDefinitionFields(runtimeShopNodeDefinition, "shop", "Shop", StageNodeType.Shop, GetRuntimeShopBehaviour(), false);
            ApplySerializedField(runtimeShopNodeDefinition, "popupTitle", "Shop");
            ApplySerializedField(runtimeShopNodeDefinition, "popupMessage", "Spend gold on one or more upgrades.");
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

    private sealed class ManagerDefinitionResolver : IStageNodeDefinitionResolver
    {
        private readonly StageRouteManager owner;

        public ManagerDefinitionResolver(StageRouteManager owner)
        {
            this.owner = owner;
        }

        public StageNodeDefinition ResolveStartNodeDefinition()
        {
            return owner.ResolveStartNodeDefinition();
        }

        public StageNodeDefinition ResolveMiddleNodeDefinition(int stageNumber)
        {
            return owner.ResolveMiddleNodeDefinition(stageNumber);
        }

        public StageNodeDefinition ResolveBossNodeDefinition()
        {
            return owner.ResolveBossNodeDefinition();
        }
    }
    #endregion
}
