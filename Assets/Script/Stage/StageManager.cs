using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스테이지 런의 생성, 노드 진입, 노드 완료, 실행 문맥 제공을 담당하는 매니저입니다.
/// </summary>
public class StageManager : Singleton<StageManager>, IStageExecutionContext, IStageBattleEnemyProvider
{
    /// <summary>
    /// 런에서 첫 노드가 사용하는 기본 스테이지 번호입니다.
    /// </summary>
    public const int StartStageNumber = 1;

    /// <summary>
    /// 현재 실행 중인 노드의 스테이지 번호입니다.
    /// </summary>
    [Header("Route Progress")]
    [Min(StartStageNumber)] public int currentStage = StartStageNumber;

    /// <summary>
    /// 현재 런에 사용할 최상위 설정 에셋입니다.
    /// </summary>
    [Header("Stage Run Config")]
    [SerializeField] private StageRunConfiguration stageRunConfiguration;

    /// <summary>
    /// 새 런 생성 시 무작위 시드를 사용할지 여부입니다.
    /// </summary>
    [SerializeField] private bool useRandomSeed = true;

    /// <summary>
    /// 고정 시드 모드에서 사용할 시드 값입니다.
    /// </summary>
    [SerializeField] private int fixedSeed = 12345;

    /// <summary>
    /// 일반 전투 노드가 사용할 기본 적 데이터입니다.
    /// </summary>
    [Header("Fallback Target/Enemy Data")]
    public UnitData stageEnemyData;

    /// <summary>
    /// 보스 전투 노드가 사용할 기본 적 데이터입니다.
    /// </summary>
    [SerializeField] private UnitData bossEnemyData;

    /// <summary>
    /// 보상과 상점 노드에서 사용할 보상 UI 매니저입니다.
    /// </summary>
    [Header("Reward UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    /// <summary>
    /// 스테이지 번호별 보상 풀 테이블입니다.
    /// </summary>
    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;

    /// <summary>
    /// 보상 테이블에서 값을 찾을 때 사용할 기본 보상 풀입니다.
    /// </summary>
    [SerializeField] private RewardPoolData fallbackRewardPool;

    /// <summary>
    /// 상점 노드가 사용할 기본 상점 풀입니다.
    /// </summary>
    [Header("Shop Data")]
    [SerializeField] private ShopPoolData fallbackShopPool;

    /// <summary>
    /// 게임오버 화면을 표시할 UI 컨트롤러입니다.
    /// </summary>
    [Header("Game Over UI")]
    [SerializeField] private GameOverUIController gameOverUIController;

    /// <summary>
    /// 현재 라우트 제공자가 생성한 런타임 노드 목록입니다.
    /// </summary>
    private readonly List<StageNodeRuntimeData> generatedStageNodes = new List<StageNodeRuntimeData>();

    /// <summary>
    /// 현재 런의 라우트 진행 규칙을 제공하는 객체입니다.
    /// </summary>
    private IStageRouteProvider routeProvider;

    /// <summary>
    /// 같은 노드가 중복 완료 처리되는 흐름을 막는 예약 상태입니다.
    /// </summary>
    private bool nodeCompletionScheduled;

    /// <summary>
    /// 현재 실행 중인 스테이지 노드의 런타임 데이터입니다.
    /// </summary>
    private StageNodeRuntimeData currentNodeData;

    /// <summary>
    /// 노드 실행 기능 서비스를 타입별로 보관하는 레지스트리입니다.
    /// </summary>
    private StageExecutionServiceRegistry executionServices;

    /// <summary>
    /// 현재 라우트 제공자가 생성한 런타임 노드 목록을 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeRuntimeData> GeneratedStageNodes => generatedStageNodes;

    /// <summary>
    /// 현재 런에 연결된 최상위 설정 에셋을 반환합니다.
    /// </summary>
    public StageRunConfiguration CurrentRunConfiguration => stageRunConfiguration;

    /// <summary>
    /// 현재 실행 중인 노드 데이터를 반환합니다.
    /// </summary>
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;

    /// <summary>
    /// 현재 라우트 제공자가 알려주는 실행 대상 노드입니다.
    /// </summary>
    public StageNodeRuntimeData CurrentNode => routeProvider != null ? routeProvider.GetCurrentNode() : null;

    /// <summary>
    /// 현재 경로 제공자가 런 완료 상태인지 알려줍니다.
    /// </summary>
    public bool IsRunCompleted => routeProvider != null && routeProvider.IsRunCompleted;

    /// <summary>
    /// 일반 전투 노드가 사용할 기본 적 데이터를 반환합니다.
    /// </summary>
    public UnitData DefaultBattleEnemyData => stageEnemyData;

    /// <summary>
    /// 보스 전투 노드가 사용할 기본 적 데이터를 반환합니다.
    /// </summary>
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;

    /// <summary>
    /// 라우트가 생성되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action<IReadOnlyList<StageNodeRuntimeData>> OnStageRouteGenerated;

    /// <summary>
    /// 라우트 표시 상태가 변경되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action OnRouteChanged;

    /// <summary>
    /// 현재 실행 대상 노드가 변경되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action<StageNodeRuntimeData> OnCurrentNodeChanged;

    /// <summary>
    /// 노드 완료가 라우트에 반영되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action<StageNodeRuntimeData> OnNodeCompleted;

    /// <summary>
    /// 현재 런이 완료되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action OnRunCleared;

    /// <summary>
    /// 노드 완료 사실을 외부 구독자에게 알리는 이벤트입니다.
    /// </summary>
    public event System.Action OnStageFinished;

    /// <summary>
    /// 노드 진입 사실을 외부 구독자에게 알리는 이벤트입니다.
    /// </summary>
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

    /// <summary>
    /// 싱글톤 초기화와 실행 서비스 등록을 수행합니다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        InitializeExecutionServices();
    }

    /// <summary>
    /// 노드 실행에 필요한 기능 서비스를 등록합니다.
    /// </summary>
    private void InitializeExecutionServices()
    {
        executionServices = new StageExecutionServiceRegistry();
        executionServices.Register<IStageBattleEnemyProvider>(this);

        StageBattleExecutor battleExecutor = new StageBattleExecutor(
            this,
            () => BattleManager.Instance,
            UpdateDebugText,
            CompleteCurrentNode);
        executionServices.Register<IStageBattleExecutor>(battleExecutor);

        StageRewardExecutor rewardExecutor = new StageRewardExecutor(
            this,
            rewardStageTable,
            fallbackRewardPool,
            battleExecutor.GetAliveAllies,
            battleExecutor.FullHealLivingAllies,
            ResolveRewardUIManager,
            UpdateDebugText,
            CompleteCurrentNode);
        executionServices.Register<IStageRewardExecutor>(rewardExecutor);

        StageShopExecutor shopExecutor = new StageShopExecutor(
            this,
            ResolveRewardUIManager,
            rewardExecutor.CanApplyReward,
            rewardExecutor.ApplyReward,
            UpdateDebugText,
            fallbackShopPool);
        executionServices.Register<IStageShopExecutor>(shopExecutor);
    }

    /// <summary>
    /// 로비에서 선택한 런 설정을 현재 스테이지 매니저에 지정합니다.
    /// </summary>
    public void SetRunConfiguration(StageRunConfiguration config)
    {
        stageRunConfiguration = config;
        Debug.Log($"[StageManager] Run configuration set to: {(config != null ? config.name : "null")}");
    }

    /// <summary>
    /// 새 런 상태를 초기화하고 첫 노드에 진입합니다.
    /// </summary>
    public void InitializeNewRun()
    {
        Debug.Log("[StageManager] 새 게임: 맵 뼈대를 처음부터 생성합니다.");
        currentStage = StartStageNumber;
        ResetRunState();
        BuildStageRun();
        EnterCurrentStageNode();
    }

    /// <summary>
    /// 현재 경로 제공자의 진행 상태를 저장 데이터로 캡처합니다.
    /// </summary>
    public StageRouteSaveData CaptureRouteSaveData()
    {
        return routeProvider != null ? routeProvider.CaptureSaveData() : new StageRouteSaveData();
    }

    /// <summary>
    /// 저장된 경로 상태를 현재 실행 문맥으로 복구하고 현재 노드에 진입합니다.
    /// </summary>
    public void RestoreRouteFromSaveData(StageRouteSaveData saveData)
    {
        if (saveData == null || saveData.generatedNodes == null || saveData.generatedNodes.Count == 0)
        {
            InitializeNewRun();
            return;
        }

        Debug.Log($"[StageManager] 세이브 파일 로드: {saveData.routeMode} 루트 복구중...");

        generatedStageNodes.Clear();
        routeProvider = stageRunConfiguration != null ? stageRunConfiguration.CreateRouteProvider() : null;
        if (routeProvider == null)
        {
            Debug.LogWarning("[StageManager] Route provider could not be created because route configuration is missing.");
            return;
        }
        routeProvider.Restore(new StageRunContext(stageRunConfiguration, 0), saveData);
        SyncGeneratedNodesFromProvider();

        StageNodeRuntimeData currentNode = routeProvider.GetCurrentNode();
        currentStage = currentNode != null ? currentNode.StageNumber : StartStageNumber;

        OnStageRouteGenerated?.Invoke(generatedStageNodes);
        OnRouteChanged?.Invoke();
        EnterCurrentStageNode();
    }

    /// <summary>
    /// 새 런에 포함되는 보조 진행 상태를 초기화합니다.
    /// </summary>
    private void ResetRunState()
    {
        if (RunEconomyManager.Instance != null)
            RunEconomyManager.Instance.ResetRun();

        if (RunShopStateRepository.Instance != null)
            RunShopStateRepository.Instance.ResetRun();
    }

    /// <summary>
    /// 현재 런 설정에 맞는 라우트 제공자를 생성하고 라우트 노드를 준비합니다.
    /// </summary>
    private void BuildStageRun()
    {
        generatedStageNodes.Clear();
        int generatedSeed = useRandomSeed ? System.Environment.TickCount : fixedSeed;

        Random.State previousState = Random.state;
        Random.InitState(generatedSeed);

        routeProvider = stageRunConfiguration != null ? stageRunConfiguration.CreateRouteProvider() : null;
        if (routeProvider == null)
        {
            Debug.LogWarning("[StageManager] Route provider could not be created because route configuration is missing.");
            return;
        }
        routeProvider.Initialize(new StageRunContext(stageRunConfiguration, generatedSeed));
        SyncGeneratedNodesFromProvider();

        Random.state = previousState;
        OnStageRouteGenerated?.Invoke(generatedStageNodes);
        OnRouteChanged?.Invoke();
    }

    /// <summary>
    /// 현재 라우트 제공자가 가리키는 노드에 진입합니다.
    /// </summary>
    private void EnterCurrentStageNode()
    {
        StageNodeRuntimeData nodeData = routeProvider != null ? routeProvider.GetCurrentNode() : null;
        if (nodeData == null)
        {
            Debug.LogWarning($"[StageManager] Stage node for stage {currentStage} was not found.");
            return;
        }

        currentStage = nodeData.StageNumber;

        // 맵 UI 및 진행 텍스트 등의 업데이트는 런 진행을 관리하는 이 매니저에서 호출합니다.
        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(nodeData);

        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.UpdateStageText(nodeData);

        OnCurrentNodeChanged?.Invoke(nodeData);
        ExecuteNode(nodeData);
    }

    /// <summary>
    /// 지연 뒤 현재 노드 완료 처리를 요청합니다.
    /// </summary>
    public void MoveToNextNode()
    {
        StartCoroutine(NextStageRoutine());
    }

    /// <summary>
    /// 현재 라우트 제공자가 구현한 확장 기능을 요청합니다.
    /// </summary>
    public T GetRouteFeature<T>() where T : class
    {
        return routeProvider as T;
    }

    /// <summary>
    /// 경로 제공자가 계산한 진행 결과를 메인 진행 흐름에 반영합니다.
    /// </summary>
    public void ApplyRouteProgress(StageRouteProgressResult progressResult)
    {
        SyncGeneratedNodesFromProvider();

        if (progressResult.CompletedNode != null)
            OnNodeCompleted?.Invoke(progressResult.CompletedNode);

        switch (progressResult.State)
        {
            case StageRouteProgressState.EnterCurrentNode:
                OnRouteChanged?.Invoke();
                EnterCurrentStageNode();
                break;
            case StageRouteProgressState.AwaitingRouteInput:
                OnRouteChanged?.Invoke();
                break;
            case StageRouteProgressState.RunCompleted:
                Debug.Log("[StageManager] All stages cleared. Route End!");
                OnRunCleared?.Invoke();
                HandleRunCleared();
                break;
            case StageRouteProgressState.None:
            default:
                OnRouteChanged?.Invoke();
                break;
        }
    }

    /// <summary>
    /// 현재 노드 완료 사실을 경로 제공자에 전달하고 계산된 진행 결과를 적용합니다.
    /// </summary>
    public void NotifyNodeCompleted(string nodeUid)
    {
        if (routeProvider == null)
            return;

        ApplyRouteProgress(routeProvider.CompleteCurrentNode(nodeUid));
    }

    /// <summary>
    /// 노드 실행에 필요한 기능 서비스를 반환합니다.
    /// </summary>
    public T GetService<T>() where T : class
    {
        return executionServices != null ? executionServices.Get<T>() : null;
    }

    /// <summary>
    /// 전달받은 노드 데이터를 현재 노드로 등록하고 노드 실행 흐름을 시작합니다.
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

    /// <summary>
    /// 현재 노드 정의가 가진 실행 흐름을 수행합니다.
    /// </summary>
    private IEnumerator RunCurrentNode(StageNodeRuntimeData nodeData)
    {
        Debug.Log($"[StageManager] Executing Node Logic: Stage {nodeData.StageNumber}: {nodeData.DisplayName} ({nodeData.NodeType})");
        yield return nodeData.Definition.Execute(this, nodeData);
    }

    /// <summary>
    /// 현재 노드를 완료 처리하고 라우트 진행에 반영합니다.
    /// </summary>
    public void CompleteCurrentNode()
    {
        if (currentNodeData == null || currentNodeData.IsCompleted || nodeCompletionScheduled)
            return;

        nodeCompletionScheduled = true;
        currentNodeData.MarkCompleted();

        OnStageFinished?.Invoke();
        NotifyNodeCompleted(currentNodeData.NodeUid);
    }

    /// <summary>
    /// 전투 승리 시 노드 정의의 완료 규칙에 따라 현재 노드를 완료합니다.
    /// </summary>
    public void StageClear()
    {
        if (currentNodeData == null)
            return;

        Debug.Log($"[StageManager] Stage {currentNodeData.StageNumber} battle cleared.");
        Debug.Log($"[StageManager] Gold after clearing stage {currentNodeData.StageNumber}: {GetCurrentGold()}");
        UpdateDebugText($"Stage {currentNodeData.StageNumber} Cleared!");

        if (currentNodeData.Definition != null && currentNodeData.Definition.CompletesOnBattleClear)
            CompleteCurrentNode();
    }

    /// <summary>
    /// 전투 루프를 멈추고 게임오버 UI를 표시합니다.
    /// </summary>
    public void GameOver()
    {
        UpdateDebugText("Player Dead. Game Over!");

        if (BattleManager.Instance != null)
            BattleManager.Instance.StopBattleLoop();

        GameOverUIController ui = gameOverUIController != null
            ? gameOverUIController
            : FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);

        if (ui == null)
            ui = GameOverUIController.CreateRuntimeInstance();

        if (ui != null)
            ui.Show();
        else
            Debug.LogWarning("[StageManager] GameOverUIController was not found.");
    }

    /// <summary>
    /// 스테이지 진행 메시지를 전투 UI의 디버그 텍스트 영역에 전달합니다.
    /// </summary>
    public void UpdateDebugText(string message)
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.UpdateDebugText(message);
    }

    /// <summary>
    /// 지연 뒤 현재 노드 완료 처리를 요청하는 코루틴입니다.
    /// </summary>
    private IEnumerator NextStageRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        StageNodeRuntimeData currentNode = routeProvider != null ? routeProvider.GetCurrentNode() : null;
        if (currentNode != null)
            NotifyNodeCompleted(currentNode.NodeUid);
    }

    /// <summary>
    /// 라우트 제공자의 노드 목록을 매니저의 읽기 전용 목록에 동기화합니다.
    /// </summary>
    private void SyncGeneratedNodesFromProvider()
    {
        generatedStageNodes.Clear();
        if (routeProvider != null)
            generatedStageNodes.AddRange(routeProvider.GetAllNodes());
    }

    /// <summary>
    /// 보상과 상점 노드에서 사용할 보상 UI 매니저를 반환합니다.
    /// </summary>
    private RewardUIManager ResolveRewardUIManager()
    {
        return rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
    }

    /// <summary>
    /// 현재 런의 골드 수량을 반환합니다.
    /// </summary>
    private static int GetCurrentGold()
    {
        return RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : 0;
    }

    /// <summary>
    /// 런 종료 후 로비 상태로 복귀합니다.
    /// </summary>
    private static void HandleRunCleared()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ReturnToLobby();
    }
}
