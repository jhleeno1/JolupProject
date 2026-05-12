using UnityEngine;

/// <summary>
/// 튜토리얼 라우트가 사용할 단일 노드 설정입니다.
/// </summary>
[CreateAssetMenu(fileName = "TutorialRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Tutorial Route Configuration")]
public class TutorialStageRouteConfiguration : SingleNodeStageRouteConfiguration
{
    /// <summary>
    /// 튜토리얼 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.Tutorial;
}
