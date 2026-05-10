using System;
using System.Collections.Generic;
using UnityEngine;

public class DagStageRouteProvider : IStageRouteProvider
{
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();
    private readonly Dictionary<string, StageNodeRuntimeData> nodeByUid = new Dictionary<string, StageNodeRuntimeData>();
    private StageRunContext context;
    private string currentNodeUid;
    private bool isRunCompleted;

    public bool IsRunCompleted => isRunCompleted;

    public void Initialize(StageRunContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        nodeByUid.Clear();
        isRunCompleted = false;

        GenerateRoute();
    }

    public StageNodeRuntimeData GetCurrentNode()
    {
        return !string.IsNullOrEmpty(currentNodeUid) && nodeByUid.TryGetValue(currentNodeUid, out StageNodeRuntimeData node)
            ? node
            : null;
    }

    public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
    {
        return nodes;
    }

    public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes()
    {
        StageNodeRuntimeData current = GetCurrentNode();
        if (current == null || !current.IsCompleted)
            return Array.Empty<StageNodeRuntimeData>();

        List<StageNodeRuntimeData> selectable = new List<StageNodeRuntimeData>();
        foreach (string childUid in current.ChildNodeIds)
        {
            if (nodeByUid.TryGetValue(childUid, out StageNodeRuntimeData child) && !child.IsCompleted)
                selectable.Add(child);
        }

        return selectable;
    }

    public bool CanSelectNode(string nodeUid)
    {
        IReadOnlyList<StageNodeRuntimeData> selectable = GetSelectableNextNodes();
        for (int i = 0; i < selectable.Count; i++)
        {
            if (selectable[i].NodeUid == nodeUid)
                return true;
        }

        return false;
    }

    public void SelectNode(string nodeUid)
    {
        if (!CanSelectNode(nodeUid))
            return;

        currentNodeUid = nodeUid;
    }

    public void NotifyNodeCompleted(string nodeUid)
    {
        if (nodeUid != currentNodeUid || !nodeByUid.TryGetValue(nodeUid, out StageNodeRuntimeData node))
            return;

        node.MarkCompleted();
        isRunCompleted = node.NodeType == StageNodeType.Boss || node.ChildNodeIds.Count == 0;
    }

    public StageRouteSaveData CaptureSaveData()
    {
        return new StageRouteSaveData
        {
            routeMode = StageRouteMode.Dag,
            seed = context != null ? context.Seed : 0,
            currentNodeUid = currentNodeUid,
            generatedNodes = new List<StageNodeRuntimeData>(nodes)
        };
    }

    public void Restore(StageRunContext context, StageRouteSaveData saveData)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        nodeByUid.Clear();

        if (saveData != null && saveData.generatedNodes != null)
        {
            nodes.AddRange(saveData.generatedNodes);
            for (int i = 0; i < nodes.Count; i++)
                nodeByUid[nodes[i].NodeUid] = nodes[i];
            currentNodeUid = saveData.currentNodeUid;
        }

        StageNodeRuntimeData current = GetCurrentNode();
        isRunCompleted = current != null && current.IsCompleted && (current.NodeType == StageNodeType.Boss || current.ChildNodeIds.Count == 0);
    }

    private void GenerateRoute()
    {
        StageRunConfiguration config = context.Config;
        int finalDepth = Mathf.Max(2, config != null ? config.finalDepth : 4);
        Vector2Int range = config != null ? config.nodesPerDepthRange : new Vector2Int(2, 3);
        int minNodes = Mathf.Max(1, Mathf.Min(range.x, range.y));
        int maxNodes = Mathf.Max(minNodes, Mathf.Max(range.x, range.y));
        int maxOutgoing = Mathf.Max(1, config != null ? config.maxOutgoingBranches : 2);
        System.Random random = new System.Random(context.Seed);

        StageNodeRuntimeData start = AddNode("start", StageRouteManager.StartStageNumber, 0, 0, ResolveStart());

        List<List<StageNodeRuntimeData>> depthNodes = new List<List<StageNodeRuntimeData>>
        {
            new List<StageNodeRuntimeData> { start }
        };

        int stageNumber = StageRouteManager.StartStageNumber + 1;
        for (int depth = 1; depth < finalDepth; depth++)
        {
            int count = random.Next(minNodes, maxNodes + 1);
            List<StageNodeRuntimeData> layer = new List<StageNodeRuntimeData>();
            for (int lane = 0; lane < count; lane++)
            {
                StageNodeDefinition definition = ResolveMiddle(stageNumber);
                layer.Add(AddNode($"d{depth}_l{lane}_{stageNumber}", stageNumber, depth, lane, definition));
                stageNumber++;
            }
            depthNodes.Add(layer);
        }

        StageNodeRuntimeData boss = AddNode("boss", stageNumber, finalDepth, 0, ResolveBoss());
        depthNodes.Add(new List<StageNodeRuntimeData> { boss });

        for (int depth = 0; depth < depthNodes.Count - 1; depth++)
            ConnectLayers(depthNodes[depth], depthNodes[depth + 1], maxOutgoing, random);

        currentNodeUid = start.NodeUid;
    }

    private StageNodeRuntimeData AddNode(string uid, int stageNumber, int depth, int lane, StageNodeDefinition definition)
    {
        StageNodeRuntimeData node = new StageNodeRuntimeData(uid, stageNumber, depth, lane, definition);
        nodes.Add(node);
        nodeByUid[node.NodeUid] = node;
        return node;
    }

    private static void ConnectLayers(
        IReadOnlyList<StageNodeRuntimeData> previous,
        IReadOnlyList<StageNodeRuntimeData> next,
        int maxOutgoing,
        System.Random random)
    {
        for (int i = 0; i < next.Count; i++)
            Connect(previous[i % previous.Count], next[i]);

        for (int i = 0; i < previous.Count; i++)
        {
            int outgoingCount = Math.Min(next.Count, random.Next(1, maxOutgoing + 1));
            for (int j = 0; j < outgoingCount; j++)
                Connect(previous[i], next[random.Next(0, next.Count)]);
        }
    }

    private static void Connect(StageNodeRuntimeData parent, StageNodeRuntimeData child)
    {
        parent.AddChild(child.NodeUid);
        child.AddParent(parent.NodeUid);
    }

    private StageNodeDefinition ResolveStart()
    {
        if (context.Config != null && context.Config.startNode != null)
            return context.Config.startNode;

        return context.DefinitionResolver.ResolveStartNodeDefinition();
    }

    private StageNodeDefinition ResolveMiddle(int stageNumber)
    {
        if (context.Config != null && context.Config.middleNodeTable != null)
        {
            StageNodeDefinition configured = context.Config.middleNodeTable.GetRandomNodeForStage(stageNumber);
            if (configured != null)
                return configured;
        }

        return context.DefinitionResolver.ResolveMiddleNodeDefinition(stageNumber);
    }

    private StageNodeDefinition ResolveBoss()
    {
        if (context.Config != null && context.Config.finalBossNode != null)
            return context.Config.finalBossNode;

        return context.DefinitionResolver.ResolveBossNodeDefinition();
    }
}
