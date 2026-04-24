using System.Collections;
using UnityEngine;

public partial class StageManager : Singleton<StageManager>
{
    [Header("Fallback Target/Enemy Data")]
    [Tooltip("Fallback enemy data used when a battle node does not provide its own enemy.")]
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

    private bool nodeCompletionScheduled;
    private StageNodeRuntimeData currentNodeData;

    public UnitData DefaultBattleEnemyData => stageEnemyData;
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;

    public event System.Action OnStageFinished;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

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

    private IEnumerator RunCurrentNode(StageNodeRuntimeData nodeData)
    {
        Debug.Log($"[StageManager] Executing Node Logic: Stage {nodeData.StageNumber}: {nodeData.DisplayName} ({nodeData.NodeType})");
        yield return nodeData.Definition.Execute(this, nodeData);
    }

    public void CompleteCurrentNode()
    {
        if (currentNodeData == null || currentNodeData.IsCompleted || nodeCompletionScheduled)
            return;

        nodeCompletionScheduled = true;
        currentNodeData.MarkCompleted();

        OnStageFinished?.Invoke();

        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.MoveToNextNode();
    }

    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentNodeData.StageNumber} battle cleared.");
        Debug.Log($"[StageManager] Gold after clearing stage {currentNodeData.StageNumber}: {GetCurrentGold()}");
        UpdateDebugText($"Stage {currentNodeData.StageNumber} Cleared!");

        if (currentNodeData != null && currentNodeData.Definition != null && currentNodeData.Definition.CompletesOnBattleClear)
            CompleteCurrentNode();
    }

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
            ui.Show(this);
        else
            Debug.LogWarning("[StageManager] GameOverUIController was not found.");
    }

    public void ReturnToHubAfterRunEnd()
    {
        CleanupRunForHubReturn();

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Lobby);
    }

    public void RestartCurrentRun()
    {
        StageRunConfiguration currentConfig = StageRouteManager.Instance != null
            ? StageRouteManager.Instance.CurrentRunConfiguration
            : null;

        CleanupRunForRestart();

        if (StageRouteManager.Instance != null && currentConfig != null)
            StageRouteManager.Instance.SetRunConfiguration(currentConfig);

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.InGame);

        GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
        if (initializer != null)
            initializer.InitializeGame(loadFromSave: false);
        else
            Debug.LogWarning("[StageManager] GameInitializer was not found for restart.");
    }

    public IEnumerator ExecuteAutoAdvanceNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesOnEnter())
            BattleFlowManager.FullHealLivingAllies();

        UpdateDebugText(nodeDefinition.ResolveEnterMessage(nodeData));
        yield return new WaitForSeconds(Mathf.Max(0f, nodeDefinition.ResolveAutoAdvanceDelay()));

        CompleteCurrentNode();
    }

    public void UpdateDebugText(string message)
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.UpdateDebugText(message);
    }

    private void HandleRunCleared()
    {
        ReturnToHubAfterRunEnd();
    }

    private void CleanupRunForHubReturn()
    {
        StopAllCoroutines();
        currentNodeData = null;
        nodeCompletionScheduled = false;

        if (BattleManager.Instance != null)
            BattleManager.Instance.ClearBattleField(clearAllies: true);

        if (InventoryManager.Instance != null)
            InventoryManager.Instance.InitializeNewInventory();

        if (RunEconomyManager.Instance != null)
            RunEconomyManager.Instance.ResetRun();

        if (RunShopStateRepository.Instance != null)
            RunShopStateRepository.Instance.ResetRun();

        if (SaveManager.Instance != null)
            SaveManager.Instance.DeleteSaveGame();
    }

    private void CleanupRunForRestart()
    {
        CleanupRunForHubReturn();
    }
}
