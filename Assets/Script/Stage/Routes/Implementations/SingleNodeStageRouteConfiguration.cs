using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 하나의 노드만 실행하는 라우트 설정과 진행 제공자를 함께 정의합니다.
/// </summary>
[CreateAssetMenu(fileName = "SingleNodeRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Single Node Route Configuration")]
public class SingleNodeStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 단일 라우트에서 실행할 노드 정의입니다.
    /// </summary>
    [SerializeField] private StageNodeDefinition node;

    /// <summary>
    /// 단일 노드 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.SingleNode;

    /// <summary>
    /// 단일 노드 라우트 제공자를 생성합니다.
    /// </summary>
    public override IStageRouteProvider CreateProvider()
    {
        return new SingleNodeRouteProvider();
    }

    /// <summary>
    /// 단일 라우트에서 실행할 노드 정의를 반환합니다.
    /// </summary>
    private StageNodeDefinition Node => node;

    /// <summary>
    /// 단일 노드 라우트의 런타임 진행 상태와 완료 처리를 담당합니다.
    /// </summary>
    private class SingleNodeRouteProvider : IStageRouteProvider
    {
        /// <summary>
        /// 단일 스테이지 런을 구성하는 런타임 노드 목록입니다.
        /// </summary>
        private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();

        /// <summary>
        /// 라우트 생성과 복구에 사용할 실행 문맥입니다.
        /// </summary>
        private StageRunContext context;

        /// <summary>
        /// 단일 스테이지 런의 완료 여부입니다.
        /// </summary>
        private bool isRunCompleted;

        /// <summary>
        /// 단일 스테이지 런의 완료 여부를 반환합니다.
        /// </summary>
        public bool IsRunCompleted => isRunCompleted;

        /// <summary>
        /// 설정에 지정된 하나의 노드로 런타임 라우트를 생성합니다.
        /// </summary>
        public void Initialize(StageRunContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            isRunCompleted = false;

            StageNodeDefinition definition = ResolveNodeDefinition();
            if (definition != null)
                nodes.Add(new StageNodeRuntimeData("single_stage", StageManager.StartStageNumber, 0, 0, definition));
        }

        /// <summary>
        /// 현재 실행 대상 노드를 반환합니다.
        /// </summary>
        public StageNodeRuntimeData GetCurrentNode()
        {
            return nodes.Count > 0 ? nodes[0] : null;
        }

        /// <summary>
        /// 단일 스테이지 런에 포함된 모든 노드를 반환합니다.
        /// </summary>
        public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
        {
            return nodes;
        }

        /// <summary>
        /// 현재 노드를 완료 처리하고 런 완료 상태를 반환합니다.
        /// </summary>
        public StageRouteProgressResult CompleteCurrentNode(string nodeUid)
        {
            StageNodeRuntimeData current = GetCurrentNode();
            if (current == null || current.NodeUid != nodeUid)
                return StageRouteProgressResult.None();

            current.MarkCompleted();
            isRunCompleted = true;
            return StageRouteProgressResult.RunCompleted(current);
        }

        /// <summary>
        /// 단일 스테이지 라우트 저장 데이터를 생성합니다.
        /// </summary>
        public StageRouteSaveData CaptureSaveData()
        {
            StageNodeRuntimeData current = GetCurrentNode();
            return new StageRouteSaveData
            {
                routeMode = StageRouteMode.SingleNode,
                currentNodeUid = current != null ? current.NodeUid : string.Empty,
                generatedNodes = new List<StageNodeRuntimeData>(nodes)
            };
        }

        /// <summary>
        /// 저장된 단일 스테이지 라우트 상태를 현재 실행 문맥으로 복구합니다.
        /// </summary>
        public void Restore(StageRunContext context, StageRouteSaveData saveData)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();

            if (saveData != null && saveData.generatedNodes != null && saveData.generatedNodes.Count > 0)
            {
                nodes.Add(saveData.generatedNodes[0]);
                StageNodeDefinition definition = ResolveNodeDefinition();
                if (definition != null)
                    nodes[0].BindDefinition(definition);
            }
            else
            {
                Initialize(context);
            }

            StageNodeRuntimeData current = GetCurrentNode();
            isRunCompleted = current != null && current.IsCompleted;
        }

        /// <summary>
        /// 단일 노드 설정에 지정된 노드 정의를 반환합니다.
        /// </summary>
        private StageNodeDefinition ResolveNodeDefinition()
        {
            SingleNodeStageRouteConfiguration routeConfig = context.RouteConfiguration as SingleNodeStageRouteConfiguration;
            return routeConfig != null ? routeConfig.Node : null;
        }
    }
}
