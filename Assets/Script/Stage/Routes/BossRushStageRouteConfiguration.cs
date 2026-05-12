using UnityEngine;

/// <summary>
/// 보스 러시 라우트가 사용할 순서형 노드 설정입니다.
/// </summary>
[CreateAssetMenu(fileName = "BossRushRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Boss Rush Route Configuration")]
public class BossRushStageRouteConfiguration : OrderedStageRouteConfiguration
{
    /// <summary>
    /// 보스 러시 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.BossRush;
}
