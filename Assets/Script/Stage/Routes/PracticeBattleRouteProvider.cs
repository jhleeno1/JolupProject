using System;
using System.Collections.Generic;

public class PracticeBattleRouteProvider : IStageRouteProvider
{
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();
    private StageRunContext context;
    private bool isRunCompleted;

    public bool IsRunCompleted => isRunCompleted;

    public void Initialize(StageRunContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        isRunCompleted = false;

        StageNodeDefinition definition = null;
        if (context.Config != null && context.Config.fixedNodes != null && context.Config.fixedNodes.Count > 0)
            definition = context.Config.fixedNodes[0];

        if (definition == null)
            definition = context.DefinitionResolver.ResolveMiddleNodeDefinition(StageRouteManager.StartStageNumber);

        nodes.Add(new StageNodeRuntimeData("practice_battle", StageRouteManager.StartStageNumber, 0, 0, definition));
    }

    public StageNodeRuntimeData GetCurrentNode()
    {
        return nodes.Count > 0 ? nodes[0] : null;
    }

    public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
    {
        return nodes;
    }

    public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes()
    {
        return Array.Empty<StageNodeRuntimeData>();
    }

    public bool CanSelectNode(string nodeUid)
    {
        return false;
    }

    public void SelectNode(string nodeUid)
    {
    }

    public void NotifyNodeCompleted(string nodeUid)
    {
        StageNodeRuntimeData current = GetCurrentNode();
        if (current == null || current.NodeUid != nodeUid)
            return;

        current.MarkCompleted();
        isRunCompleted = true;
    }

    public StageRouteSaveData CaptureSaveData()
    {
        StageNodeRuntimeData current = GetCurrentNode();
        return new StageRouteSaveData
        {
            routeMode = StageRouteMode.PracticeBattle,
            seed = context != null ? context.Seed : 0,
            currentNodeUid = current != null ? current.NodeUid : string.Empty,
            generatedNodes = new List<StageNodeRuntimeData>(nodes)
        };
    }

    public void Restore(StageRunContext context, StageRouteSaveData saveData)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        if (saveData != null && saveData.generatedNodes != null)
            nodes.AddRange(saveData.generatedNodes);

        StageNodeRuntimeData current = GetCurrentNode();
        isRunCompleted = current != null && current.IsCompleted;
    }
}
