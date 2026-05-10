public interface IStageNodeDefinitionResolver
{
    StageNodeDefinition ResolveStartNodeDefinition();
    StageNodeDefinition ResolveMiddleNodeDefinition(int stageNumber);
    StageNodeDefinition ResolveBossNodeDefinition();
}
