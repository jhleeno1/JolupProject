using System;

public static class StageRouteProviderFactory
{
    public static IStageRouteProvider Create(StageRunConfiguration config)
    {
        StageRouteMode routeMode = config != null ? config.routeMode : StageRouteMode.Linear;

        switch (routeMode)
        {
            case StageRouteMode.Linear:
                return new LinearStageRouteProvider();
            case StageRouteMode.Dag:
                return new DagStageRouteProvider();
            case StageRouteMode.Tutorial:
                return new TutorialRouteProvider();
            case StageRouteMode.BossRush:
                return new BossRushRouteProvider();
            case StageRouteMode.PracticeBattle:
                return new PracticeBattleRouteProvider();
            default:
                throw new ArgumentOutOfRangeException(nameof(config.routeMode), routeMode, null);
        }
    }
}
