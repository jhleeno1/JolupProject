using UnityEngine;

/// <summary>
/// 스테이지 런의 라우트 제공자 종류를 나타냅니다.
/// </summary>
public enum StageRouteMode
{
    Linear,
    SingleNode,
    Dag,
    BossRush,
    PracticeBattle
}

/// <summary>
/// 스테이지 라우트 제공자가 사용할 설정 에셋의 공통 기반입니다.
/// </summary>
public abstract class StageRouteConfiguration : ScriptableObject
{
    /// <summary>
    /// 이 설정 에셋이 연결되는 라우트 제공자 모드입니다.
    /// </summary>
    public abstract StageRouteMode RouteMode { get; }

    /// <summary>
    /// 이 설정 에셋에 맞는 라우트 제공자 인스턴스를 생성합니다.
    /// </summary>
    public abstract IStageRouteProvider CreateProvider();
}
