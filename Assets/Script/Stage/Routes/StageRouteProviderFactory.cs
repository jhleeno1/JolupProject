using System;

public static class StageRouteProviderFactory
{
    public static IStageRouteProvider Create(StageRunConfiguration config)
    {
        StageRouteMode routeMode = config != null ? config.RouteMode : StageRouteMode.Linear;
        return Create(routeMode);
    }

    public static IStageRouteProvider Create(StageRouteMode routeMode)
    {
        switch (routeMode)
        {
            case StageRouteMode.Linear:
                return new LinearStageRouteProvider();
            case StageRouteMode.SingleNode:
                return new SingleNodeRouteProvider();
            case StageRouteMode.Dag:
                return new DagStageRouteProvider();
            case StageRouteMode.BossRush:
                return new BossRushRouteProvider();
            case StageRouteMode.PracticeBattle:
                return new PracticeBattleRouteProvider();
            default:
                throw new ArgumentOutOfRangeException(nameof(routeMode), routeMode, null);
        }
    }
}
