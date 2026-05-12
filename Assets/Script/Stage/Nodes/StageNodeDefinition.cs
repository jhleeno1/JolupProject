using System.Collections;
using UnityEngine;

/// <summary>
/// 스테이지 노드의 실행 성격과 표시 분류를 나타냅니다.
/// </summary>
public enum StageNodeType
{
    Start,
    Battle,
    EliteBattle,
    Shop,
    Upgrade,
    Rest,
    Reward,
    SpecialEvent,
    Boss
}

public abstract class StageNodeDefinition : ScriptableObject
{
    [Header("Node Identity")]
    [SerializeField] private string nodeId = "stage_node";
    [SerializeField] private string displayName;
    [SerializeField] private StageNodeType nodeType = StageNodeType.Battle;

    [Header("Execution")]
    [SerializeField] private StageNodeBehaviour behaviour;
    [SerializeField] private bool completesOnBattleClear;

    public string NodeId => string.IsNullOrWhiteSpace(nodeId) ? name : nodeId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public StageNodeType NodeType => nodeType;
    public bool CompletesOnBattleClear => completesOnBattleClear;

    public IEnumerator Execute(IStageExecutionContext executionContext, StageNodeRuntimeData nodeData)
    {
        if (behaviour == null)
        {
            Debug.LogWarning($"[StageNodeDefinition] Behaviour is missing for node [{DisplayName}].");
            executionContext.CompleteCurrentNode();
            yield break;
        }

        yield return behaviour.Execute(executionContext, this, nodeData);
    }

    public virtual UnitData ResolveEnemyData(IStageExecutionContext executionContext)
    {
        return null;
    }

    public virtual RewardPoolData ResolveRewardPool(IStageExecutionContext executionContext, int stageNumber)
    {
        IStageRewardExecutor executor = executionContext.GetService<IStageRewardExecutor>();
        return executor != null ? executor.ResolveRewardPool(stageNumber) : null;
    }

    public virtual ShopPoolData ResolveShopPool(IStageExecutionContext executionContext, int stageNumber)
    {
        IStageShopExecutor executor = executionContext.GetService<IStageShopExecutor>();
        return executor != null ? executor.ResolveShopPool(stageNumber) : null;
    }

    public virtual string ResolvePopupTitle()
    {
        return DisplayName;
    }

    public virtual string ResolvePopupMessage()
    {
        return string.Empty;
    }

    public virtual bool ShouldFullHealAlliesBeforeReward()
    {
        return false;
    }

    public virtual bool ShouldFullHealAlliesOnEnter()
    {
        return false;
    }

    public virtual float ResolveAutoAdvanceDelay()
    {
        return 1f;
    }

    public virtual string ResolveEnterMessage(StageNodeRuntimeData nodeData)
    {
        return $"{DisplayName} entered.";
    }
}
