using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보스 러시 라우트가 사용할 노드 목록과 진행 제공자를 함께 정의합니다.
/// </summary>
[CreateAssetMenu(fileName = "BossRushRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Boss Rush Route Configuration")]
public class BossRushStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 보스 러시에서 순서대로 실행할 노드 정의 목록입니다.
    /// </summary>
    [SerializeField] private List<StageNodeDefinition> nodes = new List<StageNodeDefinition>();

    /// <summary>
    /// 보스 러시 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.BossRush;

    /// <summary>
    /// 보스 러시 라우트 제공자를 생성합니다.
    /// </summary>
    public override IStageRouteProvider CreateProvider()
    {
        return new BossRushRouteProvider();
    }

    /// <summary>
    /// 보스 러시 라우트에 포함된 노드 정의 목록을 반환합니다.
    /// </summary>
    private IReadOnlyList<StageNodeDefinition> Nodes => nodes;

    /// <summary>
    /// 저장 데이터 복구 시 노드 식별자에 맞는 정의를 반환합니다.
    /// </summary>
    private StageNodeDefinition FindNodeDefinition(string nodeId)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            StageNodeDefinition node = nodes[i];
            if (node != null && node.NodeId == nodeId)
                return node;
        }

        return null;
    }

    /// <summary>
    /// 보스 러시 라우트의 런타임 진행 상태와 완료 처리를 담당합니다.
    /// </summary>
    private class BossRushRouteProvider : IStageRouteProvider
    {
        private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();
        private StageRunContext context;
        private int currentIndex;
        private bool isRunCompleted;

        public bool IsRunCompleted => isRunCompleted;

        public void Initialize(StageRunContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            currentIndex = 0;
            isRunCompleted = false;

            BossRushStageRouteConfiguration routeConfig = context.RouteConfiguration as BossRushStageRouteConfiguration;
            if (routeConfig == null)
                return;

            IReadOnlyList<StageNodeDefinition> definitions = routeConfig.Nodes;
            for (int i = 0; i < definitions.Count; i++)
                nodes.Add(CreateNode(i + StageManager.StartStageNumber, i, definitions[i]));

            LinkNodes();
        }

        public StageNodeRuntimeData GetCurrentNode()
        {
            if (nodes.Count == 0 || currentIndex < 0 || currentIndex >= nodes.Count)
                return null;

            return nodes[currentIndex];
        }

        public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
        {
            return nodes;
        }

        public StageRouteProgressResult CompleteCurrentNode(string nodeUid)
        {
            StageNodeRuntimeData current = GetCurrentNode();
            if (current == null || current.NodeUid != nodeUid)
                return StageRouteProgressResult.None();

            current.MarkCompleted();
            if (currentIndex >= nodes.Count - 1)
            {
                isRunCompleted = true;
                return StageRouteProgressResult.RunCompleted(current);
            }

            currentIndex++;
            return StageRouteProgressResult.EnterCurrentNode(current, GetCurrentNode());
        }

        public StageRouteSaveData CaptureSaveData()
        {
            StageNodeRuntimeData current = GetCurrentNode();
            return new StageRouteSaveData
            {
                routeMode = StageRouteMode.BossRush,
                currentNodeUid = current != null ? current.NodeUid : string.Empty,
                generatedNodes = new List<StageNodeRuntimeData>(nodes)
            };
        }

        public void Restore(StageRunContext context, StageRouteSaveData saveData)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            if (saveData != null && saveData.generatedNodes != null)
            {
                nodes.AddRange(saveData.generatedNodes);
                RebindDefinitions();
            }

            currentIndex = 0;
            if (saveData != null)
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i].NodeUid == saveData.currentNodeUid)
                    {
                        currentIndex = i;
                        break;
                    }
                }
            }

            isRunCompleted = nodes.Count > 0 && currentIndex >= nodes.Count - 1 && nodes[currentIndex].IsCompleted;
        }

        private static StageNodeRuntimeData CreateNode(int stageNumber, int depth, StageNodeDefinition definition)
        {
            return new StageNodeRuntimeData($"boss_rush_{stageNumber}", stageNumber, depth, 0, definition);
        }

        private void LinkNodes()
        {
            for (int i = 0; i < nodes.Count - 1; i++)
            {
                nodes[i].AddChild(nodes[i + 1].NodeUid);
                nodes[i + 1].AddParent(nodes[i].NodeUid);
            }
        }

        private void RebindDefinitions()
        {
            BossRushStageRouteConfiguration routeConfig = context.RouteConfiguration as BossRushStageRouteConfiguration;
            if (routeConfig == null)
                return;

            foreach (StageNodeRuntimeData node in nodes)
            {
                StageNodeDefinition definition = routeConfig.FindNodeDefinition(node.NodeId);
                if (definition != null)
                    node.BindDefinition(definition);
            }
        }
    }
}
