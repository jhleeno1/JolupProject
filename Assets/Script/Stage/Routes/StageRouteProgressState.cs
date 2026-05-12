/// <summary>
/// 경로 제공자가 노드 완료 후 메인 진행 시스템에 전달하는 진행 상태입니다.
/// </summary>
public enum StageRouteProgressState
{
    /// <summary>
    /// 현재 상태를 유지하며 추가 진행 처리를 수행합니다.
    /// </summary>
    None,

    /// <summary>
    /// 새 현재 노드가 준비되어 실행 진입이 필요합니다.
    /// </summary>
    EnterCurrentNode,

    /// <summary>
    /// 경로 제공자가 외부 입력을 기다리는 상태입니다.
    /// </summary>
    AwaitingRouteInput,

    /// <summary>
    /// 런의 모든 진행이 완료된 상태입니다.
    /// </summary>
    RunCompleted
}
