using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 연습 전투 라우트가 사용할 단일 노드 설정과 진행 제공자를 함께 정의합니다.
/// </summary>
[CreateAssetMenu(fileName = "PracticeBattleRouteConfiguration", menuName = "ScriptableData/Stage/Routes/Practice Battle Route Configuration")]
public class PracticeBattleStageRouteConfiguration : StageRouteConfiguration
{
    /// <summary>
    /// 연습 전투에서 실행할 노드 정의입니다.
    /// </summary>
    [SerializeField] private StageNodeDefinition node;

    /// <summary>
    /// 연습 전투 라우트 모드를 반환합니다.
    /// </summary>
    public override StageRouteMode RouteMode => StageRouteMode.PracticeBattle;

    /// <summary>
    /// 연습 전투 라우트 제공자를 생성합니다.
    /// </summary>
    public override IStageRouteProvider CreateProvider()
    {
        return new PracticeBattleRouteProvider();
    }

    /// <summary>
    /// 연습 전투에서 실행할 노드 정의를 반환합니다.
    /// </summary>
    private StageNodeDefinition Node => node;

    /// <summary>
    /// 연습 전투 라우트의 런타임 진행 상태와 완료 처리를 담당합니다.
    /// </summary>
    private class PracticeBattleRouteProvider : IStageRouteProvider
    {
        private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();
        private StageRunContext context;
        private bool isRunCompleted;

        public bool IsRunCompleted => isRunCompleted;

        public void Initialize(StageRunContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            isRunCompleted = false;

            StageNodeDefinition definition = ResolveNodeDefinition();
            if (definition != null)
                nodes.Add(new StageNodeRuntimeData("practice_battle", StageManager.StartStageNumber, 0, 0, definition));
        }

        public StageNodeRuntimeData GetCurrentNode()
        {
            return nodes.Count > 0 ? nodes[0] : null;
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
            isRunCompleted = true;
            return StageRouteProgressResult.RunCompleted(current);
        }

        public StageRouteSaveData CaptureSaveData()
        {
            StageNodeRuntimeData current = GetCurrentNode();
            return new StageRouteSaveData
            {
                routeMode = StageRouteMode.PracticeBattle,
                currentNodeUid = current != null ? current.NodeUid : string.Empty,
                generatedNodes = new List<StageNodeRuntimeData>(nodes)
            };
        }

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

        private StageNodeDefinition ResolveNodeDefinition()
        {
            PracticeBattleStageRouteConfiguration routeConfig = context.RouteConfiguration as PracticeBattleStageRouteConfiguration;
            return routeConfig != null ? routeConfig.Node : null;
        }
    }
}
