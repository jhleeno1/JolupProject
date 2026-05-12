public partial class StageManager
{
    /// <summary>
    /// 전투형 노드 실행을 담당하는 기본 서비스입니다.
    /// </summary>
    private StageBattleFlowManager battleFlowManager;

    /// <summary>
    /// 전투 실행 서비스 인스턴스를 지연 생성해 반환합니다.
    /// </summary>
    private StageBattleFlowManager BattleFlowManager => battleFlowManager ??= new StageBattleFlowManager(
        this,
        () => BattleManager.Instance,
        message => UpdateDebugText(message),
        () => CompleteCurrentNode());

    /// <summary>
    /// 전투 노드 실행 서비스를 공통 레지스트리에 등록합니다.
    /// </summary>
    partial void RegisterBattleExecutionService(StageExecutionServiceRegistry registry)
    {
        registry.Register<IStageBattleExecutor>(BattleFlowManager);
    }
}
