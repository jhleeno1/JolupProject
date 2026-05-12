using UnityEngine;

/// <summary>
/// 하나의 스테이지 런이 사용할 라우트 설정을 가리키는 최상위 설정 에셋입니다.
/// </summary>
[CreateAssetMenu(fileName = "StageRunConfiguration", menuName = "ScriptableData/Stage/Stage Run Configuration")]
public class StageRunConfiguration : ScriptableObject
{
    /// <summary>
    /// 런에서 사용할 라우트 설정 에셋입니다.
    /// </summary>
    [Header("Route Provider")]
    [SerializeField] private StageRouteConfiguration routeConfiguration;

    /// <summary>
    /// 런에서 사용할 라우트 설정 에셋을 반환합니다.
    /// </summary>
    public StageRouteConfiguration RouteConfiguration => routeConfiguration;

    /// <summary>
    /// 연결된 라우트 설정이 제공하는 라우트 모드를 반환합니다.
    /// </summary>
    public StageRouteMode RouteMode => routeConfiguration != null ? routeConfiguration.RouteMode : StageRouteMode.Linear;

    /// <summary>
    /// 연결된 라우트 설정에 맞는 라우트 제공자를 생성합니다.
    /// </summary>
    public IStageRouteProvider CreateRouteProvider()
    {
        return routeConfiguration != null ? routeConfiguration.CreateProvider() : null;
    }
}
