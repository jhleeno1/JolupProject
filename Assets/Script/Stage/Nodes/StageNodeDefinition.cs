using System.Collections;
using UnityEngine;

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
    public bool CompletesOnBattleClear => completesOnBattleClear || UsesBattleCompletionByDefault();

    public IEnumerator Execute(StageManager stageManager, StageNodeRuntimeData nodeData)
    {
        if (behaviour == null)
        {
            Debug.LogWarning($"[StageNodeDefinition] Behaviour is missing for node [{DisplayName}]. Falling back to node type [{NodeType}] execution.");
            yield return ExecuteByNodeType(stageManager, nodeData);
            yield break;
        }

        yield return behaviour.Execute(stageManager, this, nodeData);
    }

    private IEnumerator ExecuteByNodeType(StageManager stageManager, StageNodeRuntimeData nodeData)
    {
        switch (NodeType)
        {
            case StageNodeType.Start:
            case StageNodeType.Rest:
                yield return stageManager.ExecuteAutoAdvanceNode(this, nodeData);
                yield break;

            case StageNodeType.Shop:
            case StageNodeType.Upgrade:
            case StageNodeType.Reward:
            case StageNodeType.SpecialEvent:
                yield return stageManager.ExecuteRewardSelectionNode(this, nodeData);
                yield break;

            case StageNodeType.Battle:
            case StageNodeType.EliteBattle:
            case StageNodeType.Boss:
                yield return stageManager.ExecuteBattleNode(this, nodeData);
                yield break;

            default:
                Debug.LogWarning($"[StageNodeDefinition] Node [{DisplayName}] has unsupported node type [{NodeType}], so it will be completed immediately.");
                stageManager.CompleteCurrentNode();
                yield break;
        }
    }

    private bool UsesBattleCompletionByDefault()
    {
        switch (nodeType)
        {
            case StageNodeType.Battle:
            case StageNodeType.EliteBattle:
            case StageNodeType.Boss:
                return true;

            default:
                return false;
        }
    }

    public virtual UnitData ResolveEnemyData(StageManager stageManager)
    {
        return null;
    }

    public virtual RewardPoolData ResolveRewardPool(StageManager stageManager, int stageNumber)
    {
        return stageManager.ResolveRewardPool(stageNumber);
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
