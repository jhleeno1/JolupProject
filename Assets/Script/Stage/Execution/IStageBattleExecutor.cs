using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 전투형 노드 실행과 아군 전투 상태 처리를 담당하는 서비스 계약입니다.
/// </summary>
public interface IStageBattleExecutor
{
    /// <summary>
    /// 전투형 노드의 실행 흐름을 시작합니다.
    /// </summary>
    IEnumerator ExecuteBattleNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData);

    /// <summary>
    /// 생존 중인 아군 목록을 반환합니다.
    /// </summary>
    List<Unit> GetAliveAllies();

    /// <summary>
    /// 생존 중인 아군을 모두 회복합니다.
    /// </summary>
    void FullHealLivingAllies();
}
