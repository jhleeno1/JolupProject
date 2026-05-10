using UnityEngine;

[CreateAssetMenu(fileName = "StageRunConfiguration", menuName = "ScriptableData/Stage/Stage Run Configuration")]
public class StageRunConfiguration : ScriptableObject
{
    [Header("Route Provider")]
    public StageRouteMode routeMode = StageRouteMode.Linear;

    [Header("Stage Structure")]
    [Tooltip("최종 스테이지 번호. 예: 2이면 Start(1) → Boss(2)로 전투 1회, 9이면 기존 구조.")]
    [Min(2)] public int finalStageNumber = 9;

    [Header("Node Definitions")]
    public StageNodeDefinition startNode;
    public StageNodeDefinition finalBossNode;
    public StageNodeGenerationTable middleNodeTable;

    [Header("DAG Route")]
    [Min(2)] public int finalDepth = 4;
    public Vector2Int nodesPerDepthRange = new Vector2Int(2, 3);
    [Min(1)] public int maxOutgoingBranches = 2;
    [Min(1)] public int maxIncomingBranches = 2;
    public bool allowPathMerge = true;

    [Header("Fixed Route")]
    public System.Collections.Generic.List<StageNodeDefinition> fixedNodes = new System.Collections.Generic.List<StageNodeDefinition>();
}
