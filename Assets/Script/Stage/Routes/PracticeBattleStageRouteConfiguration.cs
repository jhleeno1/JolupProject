using UnityEngine;

/// <summary>
/// 연습 전투 라우트가 사용할 단일 노드 설정입니다.
/// </summary>
[CreateAssetMenu(fileName = "PracticeBattleRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Practice Battle Route Configuration")]
public class PracticeBattleStageRouteConfiguration : SingleNodeStageRouteConfiguration
{
    /// <summary>
    /// 연습 전투 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.PracticeBattle;
}
