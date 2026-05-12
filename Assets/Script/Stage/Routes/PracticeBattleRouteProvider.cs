using System;
using System.Collections.Generic;

/// <summary>
/// 단일 연습 전투 노드를 제공하는 경로 구현입니다.
/// </summary>
public class PracticeBattleRouteProvider : IStageRouteProvider
{
    /// <summary>
    /// 연습 전투 경로에 포함된 노드 목록입니다.
    /// </summary>
    private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();

    /// <summary>
    /// 경로 생성에 필요한 설정과 노드 정의 해석기입니다.
    /// </summary>
    private StageRunContext context;

    /// <summary>
    /// 연습 전투 완료 여부입니다.
    /// </summary>
    private bool isRunCompleted;

    /// <summary>
    /// 연습 전투 런 완료 여부를 알려줍니다.
    /// </summary>
    public bool IsRunCompleted => isRunCompleted;

    /// <summary>
    /// 연습 전투에 사용할 단일 노드를 생성합니다.
    /// </summary>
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

    /// <summary>
    /// 현재 실행 대상인 연습 전투 노드를 반환합니다.
    /// </summary>
    public StageNodeRuntimeData GetCurrentNode()
    {
        return nodes.Count > 0 ? nodes[0] : null;
    }

    /// <summary>
    /// 연습 전투 경로의 모든 노드를 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
    {
        return nodes;
    }

    /// <summary>
    /// 연습 전투 노드를 완료 처리하고 런 완료 상태를 반환합니다.
    /// </summary>
    public StageRouteProgressResult CompleteCurrentNode(string nodeUid)
    {
        StageNodeRuntimeData current = GetCurrentNode();
        if (current == null || current.NodeUid != nodeUid)
            return StageRouteProgressResult.None();

        current.MarkCompleted();
        isRunCompleted = true;
        return StageRouteProgressResult.RunCompleted(current);
    }

    /// <summary>
    /// 연습 전투 경로 저장 데이터를 생성합니다.
    /// </summary>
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

    /// <summary>
    /// 저장된 연습 전투 경로 상태를 복구합니다.
    /// </summary>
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
