using System;
using System.Collections.Generic;

public class LinearStageRouteProvider : IStageRouteProvider
{
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();
    private StageRunContext context;
    private int currentIndex;
    private bool isRunCompleted;

    public bool IsRunCompleted => isRunCompleted;

    public void Initialize(StageRunContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        currentIndex = 0;
        isRunCompleted = false;

        StageRunConfiguration config = context.Config;
        int finalStageNumber = config != null && config.finalStageNumber >= 2
            ? config.finalStageNumber
            : StageRouteManager.FinalBossStageNumber;

        if (config != null && config.fixedNodes != null && config.fixedNodes.Count > 0)
        {
            for (int i = 0; i < config.fixedNodes.Count; i++)
                nodes.Add(CreateNode(i + 1, i, config.fixedNodes[i]));
        }
        else
        {
            nodes.Add(CreateNode(StageRouteManager.StartStageNumber, 0, ResolveStart()));

            for (int stageNumber = StageRouteManager.StartStageNumber + 1; stageNumber < finalStageNumber; stageNumber++)
                nodes.Add(CreateNode(stageNumber, stageNumber - 1, ResolveMiddle(stageNumber)));

            nodes.Add(CreateNode(finalStageNumber, finalStageNumber - 1, ResolveBoss()));
        }

        LinkLinearNodes();
    }

    public StageNodeRuntimeData GetCurrentNode()
    {
        if (nodes.Count == 0 || currentIndex < 0 || currentIndex >= nodes.Count)
            return null;

        return nodes[currentIndex];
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

        if (currentIndex >= nodes.Count - 1)
        {
            isRunCompleted = true;
            return;
        }

        currentIndex++;
    }

    public StageRouteSaveData CaptureSaveData()
    {
        StageNodeRuntimeData current = GetCurrentNode();
        return new StageRouteSaveData
        {
            routeMode = StageRouteMode.Linear,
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

        currentIndex = 0;
        if (saveData != null)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].NodeUid == saveData.currentNodeUid)
                {
                    currentIndex = i;
                    break;
                }
            }
        }

        isRunCompleted = nodes.Count > 0 && currentIndex >= nodes.Count - 1 && nodes[currentIndex].IsCompleted;
    }

    private StageNodeRuntimeData CreateNode(int stageNumber, int depth, StageNodeDefinition definition)
    {
        return new StageNodeRuntimeData($"stage_{stageNumber}", stageNumber, depth, 0, definition);
    }

    private void LinkLinearNodes()
    {
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            nodes[i].AddChild(nodes[i + 1].NodeUid);
            nodes[i + 1].AddParent(nodes[i].NodeUid);
        }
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
