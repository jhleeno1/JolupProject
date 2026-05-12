using System;
using System.Collections.Generic;

/// <summary>
/// 순차 진행형 스테이지 경로를 생성하고 현재 노드 완료에 따라 다음 노드를 준비합니다.
/// </summary>
public class LinearStageRouteProvider : IStageRouteProvider
{
    /// <summary>
    /// 순차 경로에 포함된 런타임 노드 목록입니다.
    /// </summary>
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();

    /// <summary>
    /// 경로 생성에 필요한 설정과 노드 정의 해석기입니다.
    /// </summary>
    private StageRunContext context;

    /// <summary>
    /// 현재 실행 중인 노드의 목록 인덱스입니다.
    /// </summary>
    private int currentIndex;

    /// <summary>
    /// 런 완료 여부를 저장합니다.
    /// </summary>
    private bool isRunCompleted;

    /// <summary>
    /// 현재 런의 모든 순차 노드가 완료되었는지 알려줍니다.
    /// </summary>
    public bool IsRunCompleted => isRunCompleted;

    /// <summary>
    /// 설정에 맞춰 순차 노드 목록을 생성하고 첫 노드를 현재 노드로 설정합니다.
    /// </summary>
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
    /// 생성된 순차 노드 목록을 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
    {
        return nodes;
    }

    /// <summary>
    /// 현재 노드를 완료 처리하고 다음 순차 노드 또는 런 완료 상태를 반환합니다.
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
    /// 순차 경로 저장 데이터를 생성합니다.
    /// </summary>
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

    /// <summary>
    /// 저장된 순차 경로 상태를 복구합니다.
    /// </summary>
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

    /// <summary>
    /// 스테이지 번호와 노드 정의로 순차 경로 노드를 생성합니다.
    /// </summary>
    private StageNodeRuntimeData CreateNode(int stageNumber, int depth, StageNodeDefinition definition)
    {
        return new StageNodeRuntimeData($"stage_{stageNumber}", stageNumber, depth, 0, definition);
    }

    /// <summary>
    /// 생성된 순차 노드들을 진행 순서대로 연결합니다.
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
