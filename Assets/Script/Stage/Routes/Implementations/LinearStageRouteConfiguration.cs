using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 선형 라우트가 사용할 노드 목록과 진행 제공자를 함께 정의합니다.
/// </summary>
[CreateAssetMenu(fileName = "LinearRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Linear Route Configuration")]
public class LinearStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 선형 라우트에서 순서대로 실행할 노드 정의 목록입니다.
    /// </summary>
    [SerializeField] private List<StageNodeDefinition> nodes = new List<StageNodeDefinition>();

    /// <summary>
    /// 선형 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.Linear;

    /// <summary>
    /// 선형 라우트 제공자를 생성합니다.
    /// </summary>
    public override IStageRouteProvider CreateProvider()
    {
        return new LinearStageRouteProvider();
    }

    /// <summary>
    /// 선형 라우트에 포함된 노드 정의 목록을 반환합니다.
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
    /// 선형 라우트의 런타임 진행 상태와 완료 처리를 담당합니다.
    /// </summary>
    private class LinearStageRouteProvider : IStageRouteProvider
    {
        /// <summary>
        /// 라우트에 포함된 런타임 노드 목록입니다.
        /// </summary>
        private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();

        /// <summary>
        /// 라우트 생성과 저장에 사용할 실행 문맥입니다.
        /// </summary>
        private StageRunContext context;

        /// <summary>
        /// 현재 실행 중인 노드의 목록 인덱스입니다.
        /// </summary>
        private int currentIndex;

        /// <summary>
        /// 라우트 완료 여부입니다.
        /// </summary>
        private bool isRunCompleted;

        /// <summary>
        /// 라우트 완료 여부를 반환합니다.
        /// </summary>
        public bool IsRunCompleted => isRunCompleted;

        /// <summary>
        /// 설정에 지정된 노드 목록으로 선형 라우트를 생성합니다.
        /// </summary>
        public void Initialize(StageRunContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            currentIndex = 0;
            isRunCompleted = false;

            LinearStageRouteConfiguration routeConfig = context.RouteConfiguration as LinearStageRouteConfiguration;
            if (routeConfig == null)
                return;

            IReadOnlyList<StageNodeDefinition> definitions = routeConfig.Nodes;
            for (int i = 0; i < definitions.Count; i++)
                nodes.Add(CreateNode(i + StageManager.StartStageNumber, i, definitions[i]));

            LinkLinearNodes();
        }

        /// <summary>
        /// 현재 실행 대상 노드를 반환합니다.
        /// </summary>
        public StageNodeRuntimeData GetCurrentNode()
        {
            if (nodes.Count == 0 || currentIndex < 0 || currentIndex >= nodes.Count)
                return null;

            return nodes[currentIndex];
        }

        /// <summary>
        /// 생성된 모든 노드를 반환합니다.
        /// </summary>
        public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
        {
            return nodes;
        }

        /// <summary>
        /// 현재 노드를 완료 처리하고 다음 노드 또는 런 완료 상태를 반환합니다.
        /// </summary>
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

        /// <summary>
        /// 현재 선형 라우트 상태를 저장 데이터로 생성합니다.
        /// </summary>
        public StageRouteSaveData CaptureSaveData()
        {
            StageNodeRuntimeData current = GetCurrentNode();
            return new StageRouteSaveData
            {
                routeMode = StageRouteMode.Linear,
                currentNodeUid = current != null ? current.NodeUid : string.Empty,
                generatedNodes = new List<StageNodeRuntimeData>(nodes)
            };
        }

        /// <summary>
        /// 저장된 선형 라우트 상태를 복구합니다.
        /// </summary>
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

        /// <summary>
        /// 스테이지 번호와 노드 정의로 선형 런타임 노드를 생성합니다.
        /// </summary>
        private static StageNodeRuntimeData CreateNode(int stageNumber, int depth, StageNodeDefinition definition)
        {
            return new StageNodeRuntimeData($"stage_{stageNumber}", stageNumber, depth, 0, definition);
        }

        /// <summary>
        /// 생성된 선형 노드들을 진행 순서에 따라 연결합니다.
        /// </summary>
        private void LinkLinearNodes()
        {
            for (int i = 0; i < nodes.Count - 1; i++)
            {
                nodes[i].AddChild(nodes[i + 1].NodeUid);
                nodes[i + 1].AddParent(nodes[i].NodeUid);
            }
        }

        /// <summary>
        /// 복구된 노드에 현재 라우트 설정의 노드 정의를 다시 연결합니다.
        /// </summary>
        private void RebindDefinitions()
        {
            LinearStageRouteConfiguration routeConfig = context.RouteConfiguration as LinearStageRouteConfiguration;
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
