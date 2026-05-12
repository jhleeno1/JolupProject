/// <summary>
/// 라우트 제공자가 런 생성과 복구에 사용할 공통 실행 문맥입니다.
/// </summary>
public class StageRunContext
{
    /// <summary>
    /// 실행할 런 설정과 난수 시드를 보관하는 문맥을 생성합니다.
    /// </summary>
    public StageRunContext(StageRunConfiguration config, int seed)
    {
        Config = config;
        Seed = seed;
    }

    /// <summary>
    /// 현재 런의 최상위 설정 에셋입니다.
    /// </summary>
    public StageRunConfiguration Config { get; }

    /// <summary>
    /// 라우트 생성에 사용할 난수 시드입니다.
    /// </summary>
    public int Seed { get; }

    /// <summary>
    /// 현재 런에 연결된 라우트별 설정 에셋입니다.
    /// </summary>
    public StageRouteConfiguration RouteConfiguration => Config != null ? Config.RouteConfiguration : null;
}
