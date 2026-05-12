/// <summary>
/// 라우트 진행 계산 이후 메인 진행 흐름이 처리할 상태를 나타냅니다.
/// </summary>
public enum StageRouteProgressState
{
    None,
    EnterCurrentNode,
    AwaitingRouteInput,
    RunCompleted
}

/// <summary>
/// 경로 제공자가 계산한 다음 진행 결과를 담는 값 객체입니다.
/// </summary>
public readonly struct StageRouteProgressResult
{
    /// <summary>
    /// 메인 진행 시스템이 수행할 다음 처리 상태입니다.
    /// </summary>
    public StageRouteProgressState State { get; }

    /// <summary>
    /// 방금 완료된 노드 정보입니다.
    /// </summary>
    public StageNodeRuntimeData CompletedNode { get; }

    /// <summary>
    /// 새로 실행할 현재 노드 정보입니다.
    /// </summary>
    public StageNodeRuntimeData CurrentNode { get; }

    /// <summary>
    /// 진행 결과 값 객체를 생성합니다.
    /// </summary>
    public StageRouteProgressResult(
        StageRouteProgressState state,
        StageNodeRuntimeData completedNode = null,
        StageNodeRuntimeData currentNode = null)
    {
        State = state;
        CompletedNode = completedNode;
        CurrentNode = currentNode;
    }

    /// <summary>
    /// 상태 변화가 없는 진행 결과를 생성합니다.
    /// </summary>
    public static StageRouteProgressResult None(StageNodeRuntimeData completedNode = null)
    {
        return new StageRouteProgressResult(StageRouteProgressState.None, completedNode);
    }

    /// <summary>
    /// 현재 노드 실행 진입 결과를 생성합니다.
    /// </summary>
    public static StageRouteProgressResult EnterCurrentNode(StageNodeRuntimeData completedNode, StageNodeRuntimeData currentNode)
    {
        return new StageRouteProgressResult(StageRouteProgressState.EnterCurrentNode, completedNode, currentNode);
    }

    /// <summary>
    /// 외부 입력 대기 결과를 생성합니다.
    /// </summary>
    public static StageRouteProgressResult AwaitingRouteInput(StageNodeRuntimeData completedNode)
    {
        return new StageRouteProgressResult(StageRouteProgressState.AwaitingRouteInput, completedNode);
    }

    /// <summary>
    /// 런 완료 결과를 생성합니다.
    /// </summary>
    public static StageRouteProgressResult RunCompleted(StageNodeRuntimeData completedNode)
    {
        return new StageRouteProgressResult(StageRouteProgressState.RunCompleted, completedNode);
    }
}
