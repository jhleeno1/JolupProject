using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 분기형 라우트가 사용할 생성 규칙과 노드 정의 설정입니다.
/// </summary>
[CreateAssetMenu(fileName = "DagRouteConfiguration", menuName = "ScriptableData/Stage/Routes/DAG Route Configuration")]
public class DagStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 분기형 라우트의 시작 노드 정의입니다.
    /// </summary>
    [SerializeField] private StageNodeDefinition startNode;

    /// <summary>
    /// 분기형 라우트의 최종 노드 정의입니다.
    /// </summary>
    [SerializeField] private StageNodeDefinition finalNode;

    /// <summary>
    /// 중간 깊이에 배치할 후보 노드와 가중치 목록입니다.
    /// </summary>
    [SerializeField] private List<WeightedStageNodeEntry> middleNodeEntries = new List<WeightedStageNodeEntry>();

    /// <summary>
    /// 최종 노드에 도달하기 전까지 생성할 중간 깊이 수입니다.
    /// </summary>
    [Min(2)] [SerializeField] private int finalDepth = 4;

    /// <summary>
    /// 각 중간 깊이에 생성할 노드 수 범위입니다.
    /// </summary>
    [SerializeField] private Vector2Int nodesPerDepthRange = new Vector2Int(2, 3);

    /// <summary>
    /// 한 노드에서 다음 깊이로 연결할 최대 간선 수입니다.
    /// </summary>
    [Min(1)] [SerializeField] private int maxOutgoingBranches = 2;

    /// <summary>
    /// 분기형 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.Dag;

    /// <summary>
    /// 시작 노드 정의를 반환합니다.
    /// </summary>
    public StageNodeDefinition StartNode => startNode;

    /// <summary>
    /// 최종 노드 정의를 반환합니다.
    /// </summary>
    public StageNodeDefinition FinalNode => finalNode;

    /// <summary>
    /// 최종 깊이 값을 반환합니다.
    /// </summary>
    public int FinalDepth => finalDepth;

    /// <summary>
    /// 깊이별 노드 수 범위를 반환합니다.
    /// </summary>
    public Vector2Int NodesPerDepthRange => nodesPerDepthRange;

    /// <summary>
    /// 최대 outgoing 간선 수를 반환합니다.
    /// </summary>
    public int MaxOutgoingBranches => maxOutgoingBranches;

    /// <summary>
    /// 스테이지 번호에 맞는 중간 노드 정의를 가중치 기반으로 반환합니다.
    /// </summary>
    public StageNodeDefinition GetRandomMiddleNode(int stageNumber)
    {
        List<WeightedStageNodeEntry> candidates = new List<WeightedStageNodeEntry>();
        int totalWeight = 0;

        foreach (WeightedStageNodeEntry entry in middleNodeEntries)
        {
            if (entry == null || entry.nodeDefinition == null || entry.weight <= 0 || !entry.Matches(stageNumber))
                continue;

            candidates.Add(entry);
            totalWeight += entry.weight;
        }

        if (totalWeight <= 0)
            return null;

        int roll = Random.Range(0, totalWeight);
        int accumulatedWeight = 0;

        foreach (WeightedStageNodeEntry entry in candidates)
        {
            accumulatedWeight += entry.weight;
            if (roll < accumulatedWeight)
                return entry.nodeDefinition;
        }

        return candidates[candidates.Count - 1].nodeDefinition;
    }

    /// <summary>
    /// 저장 데이터 복구 시 노드 식별자에 맞는 정의를 반환합니다.
    /// </summary>
    public StageNodeDefinition FindNodeDefinition(string nodeId)
    {
        if (startNode != null && startNode.NodeId == nodeId)
            return startNode;

        if (finalNode != null && finalNode.NodeId == nodeId)
            return finalNode;

        foreach (WeightedStageNodeEntry entry in middleNodeEntries)
        {
            if (entry != null && entry.nodeDefinition != null && entry.nodeDefinition.NodeId == nodeId)
                return entry.nodeDefinition;
        }

        return null;
    }
}
