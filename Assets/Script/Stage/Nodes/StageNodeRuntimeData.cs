using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StageNodeRuntimeData
{
    [SerializeField] private string nodeUid;
    [SerializeField] private int stageNumber;
    [SerializeField] private string nodeId;
    [SerializeField] private string displayName;
    [SerializeField] private StageNodeType nodeType;
    [SerializeField] private bool isCompleted;
    [SerializeField] private int depth;
    [SerializeField] private int lane;
    [SerializeField] private List<string> parentNodeIds = new List<string>();
    [SerializeField] private List<string> childNodeIds = new List<string>();
    [SerializeField] private List<string> tags = new List<string>();

    [NonSerialized] private StageNodeDefinition definition;

    public string NodeUid => nodeUid;
    public int StageNumber => stageNumber;
    public string NodeId => nodeId;
    public string DisplayName => displayName;
    public StageNodeType NodeType => nodeType;
    public bool IsCompleted => isCompleted;
    public int Depth => depth;
    public int Lane => lane;
    public IReadOnlyList<string> ParentNodeIds => parentNodeIds;
    public IReadOnlyList<string> ChildNodeIds => childNodeIds;
    public IReadOnlyList<string> Tags => tags;
    public StageNodeDefinition Definition => definition;

    public StageNodeRuntimeData(int stageNumber, StageNodeDefinition definition)
        : this($"stage_{stageNumber}", stageNumber, stageNumber - 1, 0, definition)
    {
    }

    public StageNodeRuntimeData(string nodeUid, int stageNumber, int depth, int lane, StageNodeDefinition definition)
    {
        this.nodeUid = string.IsNullOrWhiteSpace(nodeUid) ? Guid.NewGuid().ToString("N") : nodeUid;
        this.stageNumber = stageNumber;
        this.depth = depth;
        this.lane = lane;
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

    public void AddParent(string parentNodeUid)
    {
        if (!string.IsNullOrWhiteSpace(parentNodeUid) && !parentNodeIds.Contains(parentNodeUid))
            parentNodeIds.Add(parentNodeUid);
    }

    public void AddChild(string childNodeUid)
    {
        if (!string.IsNullOrWhiteSpace(childNodeUid) && !childNodeIds.Contains(childNodeUid))
            childNodeIds.Add(childNodeUid);
    }

    public void AddTag(string tag)
    {
        if (!string.IsNullOrWhiteSpace(tag) && !tags.Contains(tag))
            tags.Add(tag);
    }
}
