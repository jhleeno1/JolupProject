using UnityEngine;

[CreateAssetMenu(fileName = "SimpleStageNode", menuName = "ScriptableData/Stage/Simple Stage Node")]
public class SimpleStageNodeDefinition : StageNodeDefinition
{
    [Header("Auto Advance")]
    [SerializeField] private string enterMessage = "Node entered.";
    [SerializeField] private float autoAdvanceDelay = 1f;
    [SerializeField] private bool fullHealAlliesOnEnter;

    public override bool ShouldFullHealAlliesOnEnter()
    {
        return fullHealAlliesOnEnter;
    }

    public override float ResolveAutoAdvanceDelay()
    {
        return autoAdvanceDelay;
    }

    public override string ResolveEnterMessage(StageNodeRuntimeData nodeData)
    {
        return string.IsNullOrWhiteSpace(enterMessage) ? base.ResolveEnterMessage(nodeData) : enterMessage;
    }
}
