using UnityEngine;

[CreateAssetMenu(fileName = "StageRunConfiguration", menuName = "ScriptableData/Stage/Stage Run Configuration")]
public class StageRunConfiguration : ScriptableObject
{
    public StageNodeDefinition startNode;
    public StageNodeDefinition finalBossNode;
    public StageNodeGenerationTable middleNodeTable;
}
