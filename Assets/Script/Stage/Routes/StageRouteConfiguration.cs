using UnityEngine;

/// <summary>
/// 스테이지 라우트 제공자가 사용할 설정 에셋의 공통 기반입니다.
/// </summary>
public abstract class StageRouteConfiguration : ScriptableObject
{
    /// <summary>
    /// 이 설정 에셋이 연결되는 라우트 제공자 모드입니다.
    /// </summary>
    public abstract StageRouteMode RouteMode { get; }
}
