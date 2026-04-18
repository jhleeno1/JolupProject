using UnityEngine;

[CreateAssetMenu(fileName = "StageRunConfiguration", menuName = "ScriptableData/Stage/Stage Run Configuration")]
public class StageRunConfiguration : ScriptableObject
{
    [Header("Stage Structure")]
    [Tooltip("최종 스테이지 번호. 예: 2이면 Start(1) → Boss(2)로 전투 1회, 9이면 기존 구조.")]
    [Min(2)] public int finalStageNumber = 9;

    [Header("Node Definitions")]
    public StageNodeDefinition startNode;
    public StageNodeDefinition finalBossNode;
    public StageNodeGenerationTable middleNodeTable;
}
