using System.Collections.Generic;

/// <summary>
/// 스테이지 진행 구조가 메인 진행 시스템에 제공하는 공통 계약입니다.
/// </summary>
public interface IStageRouteProvider
{
    /// <summary>
    /// 런 시작에 필요한 설정, 난수 시드, 노드 정의 해석기를 주입받아 경로 상태를 준비합니다.
    /// </summary>
    void Initialize(StageRunContext context);

    /// <summary>
    /// 현재 실행 대상 노드 정보를 반환합니다.
    /// </summary>
    StageNodeRuntimeData GetCurrentNode();

    /// <summary>
    /// 현재 경로가 생성한 모든 노드 정보를 반환합니다.
    /// </summary>
    IReadOnlyList<StageNodeRuntimeData> GetAllNodes();

    /// <summary>
    /// 현재 노드 완료 통지를 받아 다음 진행 상태를 계산합니다.
    /// </summary>
    StageRouteProgressResult CompleteCurrentNode(string nodeUid);

    /// <summary>
    /// 현재 런의 모든 진행이 끝났는지 알려줍니다.
    /// </summary>
    bool IsRunCompleted { get; }

    /// <summary>
    /// 경로 상태 저장용 데이터를 캡처합니다.
    /// </summary>
    StageRouteSaveData CaptureSaveData();

    /// <summary>
    /// 저장된 경로 상태를 현재 런 컨텍스트로 복구합니다.
    /// </summary>
    void Restore(StageRunContext context, StageRouteSaveData saveData);
}
