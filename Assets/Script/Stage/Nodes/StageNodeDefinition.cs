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
    public bool CompletesOnBattleClear => completesOnBattleClear;

    public IEnumerator Execute(StageManager stageManager, StageNodeRuntimeData nodeData)
    {
        if (behaviour == null)
        {
            Debug.LogWarning($"[StageNodeDefinition] Behaviour is missing for node [{DisplayName}].");
            stageManager.CompleteCurrentNode();
            yield break;
        }

        yield return behaviour.Execute(stageManager, this, nodeData);
    }

    public virtual UnitData ResolveEnemyData(StageManager stageManager)
    {
        return null;
    }

    public virtual RewardPoolData ResolveRewardPool(StageManager stageManager, int stageNumber)
    {
        return stageManager.ResolveRewardPool(stageNumber);
    }

    public virtual ShopPoolData ResolveShopPool(StageManager stageManager, int stageNumber)
    {
        return stageManager.ResolveShopPool(stageNumber);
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
