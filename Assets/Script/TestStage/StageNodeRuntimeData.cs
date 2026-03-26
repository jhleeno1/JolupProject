using System;
using UnityEngine;

[Serializable]
public class StageNodeRuntimeData
{
    [SerializeField] private int stageNumber;
    [SerializeField] private string nodeId;
    [SerializeField] private string displayName;
    [SerializeField] private StageNodeType nodeType;
    [SerializeField] private bool isCompleted;

    [NonSerialized] private StageNodeDefinition definition;

    public int StageNumber => stageNumber;
    public string NodeId => nodeId;
    public string DisplayName => displayName;
    public StageNodeType NodeType => nodeType;
    public bool IsCompleted => isCompleted;
    public StageNodeDefinition Definition => definition;

    public StageNodeRuntimeData(int stageNumber, StageNodeDefinition definition)
    {
        this.stageNumber = stageNumber;
        BindDefinition(definition);
    }

    public void BindDefinition(StageNodeDefinition nodeDefinition)
    {
        definition = nodeDefinition;
        nodeId = nodeDefinition != null ? nodeDefinition.NodeId : string.Empty;
        displayName = nodeDefinition != null ? nodeDefinition.DisplayName : string.Empty;
        nodeType = nodeDefinition != null ? nodeDefinition.NodeType : StageNodeType.Battle;
    }

    public void MarkCompleted()
    {
        isCompleted = true;
    }
}
