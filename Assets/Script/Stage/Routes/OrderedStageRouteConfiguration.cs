using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 정해진 순서의 노드 목록으로 진행되는 라우트 설정입니다.
/// </summary>
public abstract class OrderedStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 라우트가 진행할 노드 정의 목록입니다.
    /// </summary>
    [SerializeField] private List<StageNodeDefinition> nodes = new List<StageNodeDefinition>();

    /// <summary>
    /// 라우트에 포함된 노드 정의 목록을 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeDefinition> Nodes => nodes;

    /// <summary>
    /// 저장 데이터 복구 시 노드 식별자에 맞는 정의를 반환합니다.
    /// </summary>
    public StageNodeDefinition FindNodeDefinition(string nodeId)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            StageNodeDefinition node = nodes[i];
            if (node != null && node.NodeId == nodeId)
                return node;
        }

        return null;
    }
}
