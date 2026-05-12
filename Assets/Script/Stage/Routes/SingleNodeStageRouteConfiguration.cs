using UnityEngine;

/// <summary>
/// 하나의 노드만 실행하는 라우트 설정입니다.
/// </summary>
[CreateAssetMenu(fileName = "SingleNodeRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Single Node Route Configuration")]
public class SingleNodeStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 단일 라우트에서 실행할 노드 정의입니다.
    /// </summary>
    [SerializeField] private StageNodeDefinition node;

    /// <summary>
    /// 단일 라우트에서 실행할 노드 정의를 반환합니다.
    /// </summary>
    public StageNodeDefinition Node => node;

    /// <summary>
    /// 단일 노드 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.SingleNode;
}
