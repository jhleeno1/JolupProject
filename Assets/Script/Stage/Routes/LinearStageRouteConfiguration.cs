using UnityEngine;

/// <summary>
/// 선형 라우트가 사용할 순서형 노드 설정입니다.
/// </summary>
[CreateAssetMenu(fileName = "LinearRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Linear Route Configuration")]
public class LinearStageRouteConfiguration : OrderedStageRouteConfiguration
{
    /// <summary>
    /// 선형 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.Linear;
}
