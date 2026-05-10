using System.Collections;
using UnityEngine;

public partial class StageManager : Singleton<StageManager>
{
    // 전투 노드가 별도의 적 데이터를 넘기지 않았을 때 사용할 기본 적 데이터입니다.
    [Header("Fallback Target/Enemy Data")]
    [Tooltip("Fallback enemy data used when a battle node does not provide its own enemy.")]
    public UnitData stageEnemyData;
    [SerializeField] private UnitData bossEnemyData;

    // 보상/상점 노드에서 공통으로 사용하는 UI와 데이터 테이블입니다.
    [Header("Reward UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("Reward Data")]
    [SerializeField] private RewardStageTable rewardStageTable;
    [SerializeField] private RewardPoolData fallbackRewardPool;

    [Header("Shop Data")]
    [SerializeField] private ShopPoolData fallbackShopPool;

    [Header("Game Over UI")]
    [SerializeField] private GameOverUIController gameOverUIController;

    // 같은 노드가 중복 완료 처리되지 않도록 예약 상태를 따로 기록합니다.
    private bool nodeCompletionScheduled;

    // 현재 실행 중인 스테이지 노드의 런타임 데이터입니다.
    private StageNodeRuntimeData currentNodeData;

    public UnitData DefaultBattleEnemyData => stageEnemyData;
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;

    // 노드 완료와 노드 진입을 외부 UI/진행 시스템에 알리는 이벤트입니다.
    public event System.Action OnStageFinished;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

    private void OnEnable()
    {
        // 런 전체가 클리어되면 로비로 복귀할 수 있도록 라우트 매니저 이벤트를 구독합니다.
        StageRouteManager routeManager = FindFirstObjectByType<StageRouteManager>();
        if (routeManager != null)
            routeManager.OnRunCleared += HandleRunCleared;
    }

    private void OnDisable()
    {
        // 비활성화 시 이벤트 구독을 해제해 중복 호출과 참조 누수를 방지합니다.
        StageRouteManager routeManager = FindFirstObjectByType<StageRouteManager>();
        if (routeManager != null)
            routeManager.OnRunCleared -= HandleRunCleared;
    }

    public void ExecuteNode(StageNodeRuntimeData nodeData)
    {
        // 노드 정의가 없는 데이터는 실행할 수 없으므로 조기에 거릅니다.
        if (nodeData == null || nodeData.Definition == null)
        {
            Debug.LogWarning("[StageManager] ExecuteNode: 전달받은 노드 데이터가 올바르지 않습니다.");
            return;
        }

        // 새 노드를 실행하기 전 완료 예약 상태를 초기화합니다.
        currentNodeData = nodeData;
        nodeCompletionScheduled = false;

        OnStageNodeEntered?.Invoke(nodeData);
        StartCoroutine(RunCurrentNode(nodeData));
    }

    private IEnumerator RunCurrentNode(StageNodeRuntimeData nodeData)
    {
        // 실제 노드 실행은 각 StageNodeDefinition이 담당합니다.
        Debug.Log($"[StageManager] Executing Node Logic: Stage {nodeData.StageNumber}: {nodeData.DisplayName} ({nodeData.NodeType})");
        yield return nodeData.Definition.Execute(this, nodeData);
    }

    public void CompleteCurrentNode()
    {
        // 이미 완료되었거나 완료 예약 중인 노드는 다시 처리하지 않습니다.
        if (currentNodeData == null || currentNodeData.IsCompleted || nodeCompletionScheduled)
            return;

        nodeCompletionScheduled = true;
        currentNodeData.MarkCompleted();

        OnStageFinished?.Invoke();

        // 노드 완료 후 경로 매니저에게 다음 노드로 이동하도록 위임합니다.
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.NotifyNodeCompleted(currentNodeData.NodeUid);
    }

    public void StageClear()
    {
        // 전투 클리어 후 디버그 출력과 현재 골드 상태를 갱신합니다.
        Debug.Log($"[StageManager] Stage {currentNodeData.StageNumber} battle cleared.");
        Debug.Log($"[StageManager] Gold after clearing stage {currentNodeData.StageNumber}: {GetCurrentGold()}");
        UpdateDebugText($"Stage {currentNodeData.StageNumber} Cleared!");

        // 전투 클리어가 곧 노드 완료인 정의만 자동으로 다음 노드로 넘깁니다.
        if (currentNodeData != null && currentNodeData.Definition != null && currentNodeData.Definition.CompletesOnBattleClear)
            CompleteCurrentNode();
    }

    public void GameOver()
    {
        // 전투 루프를 멈추고 게임 오버 UI를 찾아 표시합니다.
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

    public IEnumerator ExecuteAutoAdvanceNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        // 휴식/이벤트처럼 별도 입력 없이 일정 시간 뒤 자동 진행되는 노드 처리입니다.
        if (nodeDefinition.ShouldFullHealAlliesOnEnter())
            BattleFlowManager.FullHealLivingAllies();

        UpdateDebugText(nodeDefinition.ResolveEnterMessage(nodeData));
        yield return new WaitForSeconds(Mathf.Max(0f, nodeDefinition.ResolveAutoAdvanceDelay()));

        CompleteCurrentNode();
    }

    public void UpdateDebugText(string message)
    {
        // 스테이지 진행 메시지를 전투 UI의 디버그 텍스트 영역에 전달합니다.
        if (BattleManager.Instance != null)
            BattleManager.Instance.UpdateDebugText(message);
    }

    private void HandleRunCleared()
    {
        // 모든 노드가 끝난 런은 게임 상태를 로비로 되돌립니다.
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ReturnToLobby();
    }
}

