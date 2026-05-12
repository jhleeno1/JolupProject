/// <summary>
/// 스테이지 노드 실행 중 필요한 공통 진행 기능과 확장 서비스를 제공하는 실행 컨텍스트입니다.
/// </summary>
public interface IStageExecutionContext
{
    /// <summary>
    /// 현재 실행 중인 노드 데이터입니다.
    /// </summary>
    StageNodeRuntimeData CurrentNodeData { get; }

    /// <summary>
    /// 현재 노드의 실행 완료를 진행 시스템에 알립니다.
    /// </summary>
    void CompleteCurrentNode();

    /// <summary>
    /// 스테이지 진행 메시지를 표시 영역에 전달합니다.
    /// </summary>
    void UpdateDebugText(string message);

    /// <summary>
    /// 노드 실행에 필요한 기능 서비스를 조회합니다.
    /// </summary>
    T GetService<T>() where T : class;
}
