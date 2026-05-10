using System.Collections.Generic;

public interface IStageRouteProvider
{
    void Initialize(StageRunContext context);

    StageNodeRuntimeData GetCurrentNode();
    IReadOnlyList<StageNodeRuntimeData> GetAllNodes();
    IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes();

    bool CanSelectNode(string nodeUid);
    void SelectNode(string nodeUid);
    void NotifyNodeCompleted(string nodeUid);

    bool IsRunCompleted { get; }

    StageRouteSaveData CaptureSaveData();
    void Restore(StageRunContext context, StageRouteSaveData saveData);
}
