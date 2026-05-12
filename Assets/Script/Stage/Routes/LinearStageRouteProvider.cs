using System;
using System.Collections.Generic;

/// <summary>
/// 순서형 노드 목록을 따라 진행되는 스테이지 경로를 제공합니다.
/// </summary>
public class LinearStageRouteProvider : IStageRouteProvider
{
    /// <summary>
    /// 라우트에 포함된 런타임 노드 목록입니다.
    /// </summary>
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();

    /// <summary>
    /// 라우트 생성과 저장에 사용할 실행 문맥입니다.
    /// </summary>
    private StageRunContext context;

    /// <summary>
    /// 현재 실행 중인 노드의 목록 인덱스입니다.
    /// </summary>
    private int currentIndex;

    /// <summary>
    /// 라우트 완료 여부입니다.
    /// </summary>
    private bool isRunCompleted;

    /// <summary>
    /// 라우트 완료 여부를 반환합니다.
    /// </summary>
    public bool IsRunCompleted => isRunCompleted;

    /// <summary>
    /// 순서형 설정에 지정된 노드 목록으로 라우트를 생성합니다.
    /// </summary>
    public virtual void Initialize(StageRunContext context)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        currentIndex = 0;
        isRunCompleted = false;

        OrderedStageRouteConfiguration routeConfig = context.RouteConfiguration as OrderedStageRouteConfiguration;
        if (routeConfig == null)
            return;

        IReadOnlyList<StageNodeDefinition> definitions = routeConfig.Nodes;
        for (int i = 0; i < definitions.Count; i++)
            nodes.Add(CreateNode(i + StageRouteManager.StartStageNumber, i, definitions[i]));

        LinkLinearNodes();
    }

    /// <summary>
    /// 현재 실행 대상 노드를 반환합니다.
    /// </summary>
    public StageNodeRuntimeData GetCurrentNode()
    {
        if (nodes.Count == 0 || currentIndex < 0 || currentIndex >= nodes.Count)
            return null;

        return nodes[currentIndex];
    }

    /// <summary>
    /// 생성된 모든 노드를 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
    {
        return nodes;
    }

    /// <summary>
    /// 현재 노드를 완료 처리하고 다음 노드 또는 런 완료 상태를 반환합니다.
    /// </summary>
    public StageRouteProgressResult CompleteCurrentNode(string nodeUid)
    {
        StageNodeRuntimeData current = GetCurrentNode();
        if (current == null || current.NodeUid != nodeUid)
            return StageRouteProgressResult.None();

        current.MarkCompleted();

        if (currentIndex >= nodes.Count - 1)
        {
            isRunCompleted = true;
            return StageRouteProgressResult.RunCompleted(current);
        }

        currentIndex++;
        return StageRouteProgressResult.EnterCurrentNode(current, GetCurrentNode());
    }

    /// <summary>
    /// 현재 순서형 라우트 상태를 저장 데이터로 생성합니다.
    /// </summary>
    public virtual StageRouteSaveData CaptureSaveData()
    {
        StageNodeRuntimeData current = GetCurrentNode();
        return new StageRouteSaveData
        {
            routeMode = ResolveRouteMode(),
            seed = context != null ? context.Seed : 0,
            currentNodeUid = current != null ? current.NodeUid : string.Empty,
            generatedNodes = new List<StageNodeRuntimeData>(nodes)
        };
    }

    /// <summary>
    /// 저장된 순서형 라우트 상태를 복구합니다.
    /// </summary>
    public virtual void Restore(StageRunContext context, StageRouteSaveData saveData)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        nodes.Clear();
        if (saveData != null && saveData.generatedNodes != null)
        {
            nodes.AddRange(saveData.generatedNodes);
            RebindDefinitions();
        }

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

    /// <summary>
    /// 스테이지 번호와 노드 정의로 순서형 런타임 노드를 생성합니다.
    /// </summary>
    private static StageNodeRuntimeData CreateNode(int stageNumber, int depth, StageNodeDefinition definition)
    {
        return new StageNodeRuntimeData($"stage_{stageNumber}", stageNumber, depth, 0, definition);
    }

    /// <summary>
    /// 생성된 순서형 노드들을 진행 순서에 따라 연결합니다.
    /// </summary>
    private void LinkLinearNodes()
    {
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            nodes[i].AddChild(nodes[i + 1].NodeUid);
            nodes[i + 1].AddParent(nodes[i].NodeUid);
        }
    }

    /// <summary>
    /// 복구된 노드에 현재 라우트 설정의 노드 정의를 다시 연결합니다.
    /// </summary>
    private void RebindDefinitions()
    {
        OrderedStageRouteConfiguration routeConfig = context.RouteConfiguration as OrderedStageRouteConfiguration;
        if (routeConfig == null)
            return;

        foreach (StageNodeRuntimeData node in nodes)
        {
            StageNodeDefinition definition = routeConfig.FindNodeDefinition(node.NodeId);
            if (definition != null)
                node.BindDefinition(definition);
        }
    }

    /// <summary>
    /// 현재 라우트 설정의 라우트 모드를 반환합니다.
    /// </summary>
    private StageRouteMode ResolveRouteMode()
    {
        return context != null && context.RouteConfiguration != null
            ? context.RouteConfiguration.RouteMode
            : StageRouteMode.Linear;
    }
}
