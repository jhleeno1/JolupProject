public class StageRunContext
{
    public StageRunContext(StageRunConfiguration config, int seed, IStageNodeDefinitionResolver definitionResolver)
    {
        Config = config;
        Seed = seed;
        DefinitionResolver = definitionResolver;
    }

    public StageRunConfiguration Config { get; }
    public int Seed { get; }
    public IStageNodeDefinitionResolver DefinitionResolver { get; }
}
