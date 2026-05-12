using System.Collections;
using UnityEngine;

public partial class StageManager : Singleton<StageManager>, IStageExecutionContext, IStageBattleEnemyProvider
{
    [Header("Fallback Target/Enemy Data")]
    public UnitData stageEnemyData;
    [SerializeField] private UnitData bossEnemyData;

    [Header("Reward UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;
    [SerializeField] private RewardPoolData fallbackRewardPool;

    [Header("Shop Data")]
    [SerializeField] private ShopPoolData fallbackShopPool;

    [Header("Game Over UI")]
    [SerializeField] private GameOverUIController gameOverUIController;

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
    /// 일반 전투 노드가 사용할 기본 적 데이터입니다.
    /// </summary>
    public UnitData DefaultBattleEnemyData => stageEnemyData;

    /// <summary>
    /// 보스 전투 노드가 사용할 기본 적 데이터입니다.
    /// </summary>
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;

    /// <summary>
    /// 현재 실행 중인 노드 데이터입니다.
    /// </summary>
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;

    /// <summary>
    /// 노드 완료 시 UI와 진행 시스템에 알리는 이벤트입니다.
    /// </summary>
    public event System.Action OnStageFinished;

    /// <summary>
    /// 새 노드 진입 시 구독자에게 노드 데이터를 전달하는 이벤트입니다.
    /// </summary>
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

    /// <summary>
    /// 싱글톤 초기화 후 기본 노드 실행 서비스를 등록합니다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        InitializeExecutionServices();
    }

    /// <summary>
    /// partial 파일들이 제공하는 기본 실행 서비스를 레지스트리에 등록합니다.
    /// </summary>
    private void InitializeExecutionServices()
    {
        executionServices = new StageExecutionServiceRegistry();
        executionServices.Register<IStageBattleEnemyProvider>(this);
        RegisterBattleExecutionService(executionServices);
        RegisterRewardExecutionService(executionServices);
        RegisterShopExecutionService(executionServices);
    }

    /// <summary>
    /// 전투 실행 서비스를 등록하기 위한 partial 확장 지점입니다.
    /// </summary>
    partial void RegisterBattleExecutionService(StageExecutionServiceRegistry registry);

    /// <summary>
    /// 보상 실행 서비스를 등록하기 위한 partial 확장 지점입니다.
    /// </summary>
    partial void RegisterRewardExecutionService(StageExecutionServiceRegistry registry);

    /// <summary>
    /// 상점 실행 서비스를 등록하기 위한 partial 확장 지점입니다.
    /// </summary>
    partial void RegisterShopExecutionService(StageExecutionServiceRegistry registry);

    /// <summary>
    /// 노드 실행에 필요한 기능 서비스를 반환합니다.
    /// </summary>
    public T GetService<T>() where T : class
    {
        return executionServices != null ? executionServices.Get<T>() : null;
    }

    private void OnEnable()
    {
        StageRouteManager routeManager = FindFirstObjectByType<StageRouteManager>();
        if (routeManager != null)
            routeManager.OnRunCleared += HandleRunCleared;
    }

    private void OnDisable()
    {
        StageRouteManager routeManager = FindFirstObjectByType<StageRouteManager>();
        if (routeManager != null)
            routeManager.OnRunCleared -= HandleRunCleared;
    }

    /// <summary>
    /// 전달받은 노드 데이터를 현재 노드로 등록하고 노드 정의의 실행 흐름을 시작합니다.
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
    /// 현재 노드의 정의가 가진 behaviour 실행 코루틴을 수행합니다.
    /// </summary>
    private IEnumerator RunCurrentNode(StageNodeRuntimeData nodeData)
    {
        Debug.Log($"[StageManager] Executing Node Logic: Stage {nodeData.StageNumber}: {nodeData.DisplayName} ({nodeData.NodeType})");
        yield return nodeData.Definition.Execute(this, nodeData);
    }

    /// <summary>
    /// 현재 노드를 완료 처리하고 라우트 매니저에 완료 사실을 전달합니다.
    /// </summary>
    public void CompleteCurrentNode()
    {
        if (currentNodeData == null || currentNodeData.IsCompleted || nodeCompletionScheduled)
            return;

        nodeCompletionScheduled = true;
        currentNodeData.MarkCompleted();

        OnStageFinished?.Invoke();

        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.NotifyNodeCompleted(currentNodeData.NodeUid);
    }

    /// <summary>
    /// 전투 승리 시 노드 정의에 따라 현재 노드를 완료합니다.
    /// </summary>
    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentNodeData.StageNumber} battle cleared.");
        Debug.Log($"[StageManager] Gold after clearing stage {currentNodeData.StageNumber}: {GetCurrentGold()}");
        UpdateDebugText($"Stage {currentNodeData.StageNumber} Cleared!");

        if (currentNodeData != null && currentNodeData.Definition != null && currentNodeData.Definition.CompletesOnBattleClear)
            CompleteCurrentNode();
    }

    /// <summary>
    /// 전투 루프를 멈추고 게임 오버 UI를 표시합니다.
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
    /// 현재 런의 골드 수량을 반환합니다.
    /// </summary>
    private int GetCurrentGold()
    {
        return RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : 0;
    }

    /// <summary>
    /// 런 종료 이벤트를 받아 로비 상태로 복귀합니다.
    /// </summary>
    private void HandleRunCleared()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ReturnToLobby();
    }
}
