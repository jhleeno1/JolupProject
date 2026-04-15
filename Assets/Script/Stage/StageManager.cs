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

    private bool nodeCompletionScheduled;
    private StageNodeRuntimeData currentNodeData;

    public UnitData DefaultBattleEnemyData => stageEnemyData != null ? stageEnemyData : (BattleManager.Instance != null ? BattleManager.Instance.enemyUnit : null);
    public UnitData DefaultBossEnemyData => bossEnemyData != null ? bossEnemyData : DefaultBattleEnemyData;
    public StageNodeRuntimeData CurrentNodeData => currentNodeData;

    public event System.Action OnStageFinished;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

    protected override void Awake()
    {
        base.Awake();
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
}
