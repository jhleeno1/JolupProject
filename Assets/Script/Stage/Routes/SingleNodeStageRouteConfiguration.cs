using UnityEngine;

/// <summary>
/// 하나의 노드만 실행하는 라우트 설정입니다.
/// </summary>
public abstract class SingleNodeStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 단일 라우트에서 실행할 노드 정의입니다.
    /// </summary>
    [SerializeField] private StageNodeDefinition node;

    /// <summary>
    /// 단일 라우트에서 실행할 노드 정의를 반환합니다.
    /// </summary>
    public StageNodeDefinition Node => node;
}
