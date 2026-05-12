using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 분기형 유향 비순환 스테이지 경로를 생성하고 선택 입력으로 현재 노드를 갱신합니다.
/// </summary>
public class DagStageRouteProvider : IStageRouteProvider, IStageRouteChoiceProvider
{
    /// <summary>
    /// 생성된 경로 노드 목록입니다.
    /// </summary>
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();

    /// <summary>
    /// 노드 고유 값으로 런타임 노드를 빠르게 찾기 위한 색인입니다.
    /// </summary>
    private readonly Dictionary<string, StageNodeRuntimeData> nodeByUid = new Dictionary<string, StageNodeRuntimeData>();

    /// <summary>
    /// 경로 생성에 필요한 설정과 노드 정의 해석기입니다.
    /// </summary>
    private StageRunContext context;

    /// <summary>
    /// 현재 실행 중인 노드의 고유 값입니다.
    /// </summary>
    private string currentNodeUid;

    /// <summary>
    /// 런 완료 여부를 저장합니다.
    /// </summary>
    private bool isRunCompleted;

    /// <summary>
    /// 현재 런의 모든 진행이 완료되었는지 알려줍니다.
    /// </summary>
    public bool IsRunCompleted => isRunCompleted;

    /// <summary>
    /// 설정과 시드에 따라 분기형 경로를 생성합니다.
    /// </summary>
    public void Initialize(StageRunContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        nodeByUid.Clear();
        isRunCompleted = false;

        GenerateRoute();
    }

    /// <summary>
    /// 현재 실행 대상 노드를 반환합니다.
    /// </summary>
    public StageNodeRuntimeData GetCurrentNode()
    {
        return !string.IsNullOrEmpty(currentNodeUid) && nodeByUid.TryGetValue(currentNodeUid, out StageNodeRuntimeData node)
            ? node
            : null;
    }

    /// <summary>
    /// 생성된 모든 경로 노드를 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
    {
        return nodes;
    }

    /// <summary>
    /// 현재 선택 가능한 다음 경로 선택지를 반환합니다.
    /// </summary>
    public IReadOnlyList<StageRouteChoice> GetAvailableChoices()
    {
        StageNodeRuntimeData current = GetCurrentNode();
        if (current == null || !current.IsCompleted)
            return Array.Empty<StageRouteChoice>();

        List<StageRouteChoice> choices = new List<StageRouteChoice>();
        foreach (string childUid in current.ChildNodeIds)
        {
            if (nodeByUid.TryGetValue(childUid, out StageNodeRuntimeData child) && !child.IsCompleted)
                choices.Add(new StageRouteChoice(child.NodeUid, child, child.DisplayName));
        }

        return choices;
    }

    /// <summary>
    /// 선택지 입력을 현재 노드에 반영하고 새 노드 진입 결과를 반환합니다.
    /// </summary>
    public StageRouteProgressResult ChooseRoute(string choiceId)
    {
        IReadOnlyList<StageRouteChoice> choices = GetAvailableChoices();
        for (int i = 0; i < choices.Count; i++)
        {
            if (choices[i].ChoiceId == choiceId)
            {
                currentNodeUid = choices[i].Node.NodeUid;
                return StageRouteProgressResult.EnterCurrentNode(null, choices[i].Node);
            }
        }

        return StageRouteProgressResult.None();
    }

    /// <summary>
    /// 현재 노드를 완료 처리하고 선택 대기 또는 런 완료 상태를 반환합니다.
    /// </summary>
    public StageRouteProgressResult CompleteCurrentNode(string nodeUid)
    {
        if (nodeUid != currentNodeUid || !nodeByUid.TryGetValue(nodeUid, out StageNodeRuntimeData node))
            return StageRouteProgressResult.None();

        node.MarkCompleted();
        isRunCompleted = node.NodeType == StageNodeType.Boss || node.ChildNodeIds.Count == 0;
        if (isRunCompleted)
            return StageRouteProgressResult.RunCompleted(node);

        return StageRouteProgressResult.AwaitingRouteInput(node);
    }

    /// <summary>
    /// 분기형 경로 저장 데이터를 생성합니다.
    /// </summary>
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

    /// <summary>
    /// 저장된 분기형 경로 상태를 복구합니다.
    /// </summary>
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

    /// <summary>
    /// 설정된 깊이와 난수 시드에 따라 전체 경로 노드를 생성합니다.
    /// </summary>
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

    /// <summary>
    /// 경로 노드를 만들고 내부 목록과 색인에 등록합니다.
    /// </summary>
    private StageNodeRuntimeData AddNode(string uid, int stageNumber, int depth, int lane, StageNodeDefinition definition)
    {
        StageNodeRuntimeData node = new StageNodeRuntimeData(uid, stageNumber, depth, lane, definition);
        nodes.Add(node);
        nodeByUid[node.NodeUid] = node;
        return node;
    }

    /// <summary>
    /// 인접한 두 깊이의 노드를 진행 가능한 간선으로 연결합니다.
    /// </summary>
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

    /// <summary>
    /// 부모 노드와 자식 노드의 연결 정보를 서로 등록합니다.
    /// </summary>
    private static void Connect(StageNodeRuntimeData parent, StageNodeRuntimeData child)
    {
        parent.AddChild(child.NodeUid);
        child.AddParent(parent.NodeUid);
    }

    /// <summary>
    /// 시작 노드 정의를 설정 또는 해석기에서 가져옵니다.
    /// </summary>
    private StageNodeDefinition ResolveStart()
    {
        if (context.Config != null && context.Config.startNode != null)
            return context.Config.startNode;

        return context.DefinitionResolver.ResolveStartNodeDefinition();
    }

    /// <summary>
    /// 중간 노드 정의를 설정 또는 해석기에서 가져옵니다.
    /// </summary>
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

    /// <summary>
    /// 보스 노드 정의를 설정 또는 해석기에서 가져옵니다.
    /// </summary>
    private StageNodeDefinition ResolveBoss()
    {
        if (context.Config != null && context.Config.finalBossNode != null)
            return context.Config.finalBossNode;

        return context.DefinitionResolver.ResolveBossNodeDefinition();
    }
}
