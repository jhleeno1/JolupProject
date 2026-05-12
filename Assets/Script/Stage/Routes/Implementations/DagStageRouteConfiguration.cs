using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 외부 선택 입력이 필요한 경로 제공자가 선택 기능을 노출하는 확장 계약입니다.
/// </summary>
public interface IStageRouteChoiceProvider
{
    /// <summary>
    /// 현재 선택 가능한 경로 선택지를 반환합니다.
    /// </summary>
    IReadOnlyList<StageRouteChoice> GetAvailableChoices();

    /// <summary>
    /// 선택지 입력을 적용하고 다음 진행 결과를 반환합니다.
    /// </summary>
    StageRouteProgressResult ChooseRoute(string choiceId);
}

/// <summary>
/// 선택형 경로 제공자가 UI에 전달하는 선택지 정보입니다.
/// </summary>
public readonly struct StageRouteChoice
{
    /// <summary>
    /// 선택지를 식별하는 고유 값입니다.
    /// </summary>
    public string ChoiceId { get; }

    /// <summary>
    /// 선택지에 연결된 노드 정보입니다.
    /// </summary>
    public StageNodeRuntimeData Node { get; }

    /// <summary>
    /// UI에 표시할 선택지 이름입니다.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// 선택지 값 객체를 생성합니다.
    /// </summary>
    public StageRouteChoice(string choiceId, StageNodeRuntimeData node, string displayName)
    {
        ChoiceId = choiceId;
        Node = node;
        DisplayName = displayName;
    }
}

/// <summary>
/// 분기형 라우트가 사용할 생성 규칙, 노드 정의 설정, 진행 제공자를 함께 정의합니다.
/// </summary>
[CreateAssetMenu(fileName = "DagRouteConfiguration", menuName = "ScriptableData/Stage/Routes/DAG Route Configuration")]
public class DagStageRouteConfiguration : StageRouteConfiguration
{
    [SerializeField] private StageNodeDefinition startNode;
    [SerializeField] private StageNodeDefinition finalNode;
    [SerializeField] private List<WeightedStageNodeEntry> middleNodeEntries = new List<WeightedStageNodeEntry>();
    [Min(2)] [SerializeField] private int finalDepth = 4;
    [SerializeField] private Vector2Int nodesPerDepthRange = new Vector2Int(2, 3);
    [Min(1)] [SerializeField] private int maxOutgoingBranches = 2;

    public override StageRouteMode RouteMode => StageRouteMode.Dag;

    public override IStageRouteProvider CreateProvider()
    {
        return new DagStageRouteProvider();
    }

    private StageNodeDefinition StartNode => startNode;
    private StageNodeDefinition FinalNode => finalNode;
    private int FinalDepth => finalDepth;
    private Vector2Int NodesPerDepthRange => nodesPerDepthRange;
    private int MaxOutgoingBranches => maxOutgoingBranches;

    private StageNodeDefinition GetRandomMiddleNode(int stageNumber)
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

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int accumulatedWeight = 0;

        foreach (WeightedStageNodeEntry entry in candidates)
        {
            accumulatedWeight += entry.weight;
            if (roll < accumulatedWeight)
                return entry.nodeDefinition;
        }

        return candidates[candidates.Count - 1].nodeDefinition;
    }

    private StageNodeDefinition FindNodeDefinition(string nodeId)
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

    /// <summary>
    /// 분기형 스테이지 경로를 생성하고 선택 입력으로 현재 노드를 갱신합니다.
    /// </summary>
    private class DagStageRouteProvider : IStageRouteProvider, IStageRouteChoiceProvider
    {
        private readonly List<StageNodeRuntimeData> nodes = new List<StageNodeRuntimeData>();
        private readonly Dictionary<string, StageNodeRuntimeData> nodeByUid = new Dictionary<string, StageNodeRuntimeData>();
        private StageRunContext context;
        private string currentNodeUid;
        private bool isRunCompleted;

        public bool IsRunCompleted => isRunCompleted;

        public void Initialize(StageRunContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            nodeByUid.Clear();
            isRunCompleted = false;

            GenerateRoute();
        }

        public StageNodeRuntimeData GetCurrentNode()
        {
            return !string.IsNullOrEmpty(currentNodeUid) && nodeByUid.TryGetValue(currentNodeUid, out StageNodeRuntimeData node)
                ? node
                : null;
        }

        public IReadOnlyList<StageNodeRuntimeData> GetAllNodes()
        {
            return nodes;
        }

        public IReadOnlyList<StageRouteChoice> GetAvailableChoices()
        {
            StageNodeRuntimeData current = GetCurrentNode();
            if (current == null || !current.IsCompleted)
                return Array.Empty<StageRouteChoice>();

            List<StageRouteChoice> choices = new List<StageRouteChoice>();
            foreach (string childUid in current.ChildNodeIds)
            {
                if (nodeByUid.TryGetValue(childUid, out StageNodeRuntimeData child) && !child.IsCompleted)
                    choices.Add(new StageRouteChoice(child.NodeUid, child, child.DisplayName));
            }

            return choices;
        }

        public StageRouteProgressResult ChooseRoute(string choiceId)
        {
            IReadOnlyList<StageRouteChoice> choices = GetAvailableChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].ChoiceId == choiceId)
                {
                    currentNodeUid = choices[i].Node.NodeUid;
                    return StageRouteProgressResult.EnterCurrentNode(null, choices[i].Node);
                }
            }

            return StageRouteProgressResult.None();
        }

        public StageRouteProgressResult CompleteCurrentNode(string nodeUid)
        {
            if (nodeUid != currentNodeUid || !nodeByUid.TryGetValue(nodeUid, out StageNodeRuntimeData node))
                return StageRouteProgressResult.None();

            node.MarkCompleted();
            isRunCompleted = node.ChildNodeIds.Count == 0;
            if (isRunCompleted)
                return StageRouteProgressResult.RunCompleted(node);

            return StageRouteProgressResult.AwaitingRouteInput(node);
        }

        public StageRouteSaveData CaptureSaveData()
        {
            return new StageRouteSaveData
            {
                routeMode = StageRouteMode.Dag,
                currentNodeUid = currentNodeUid,
                generatedNodes = new List<StageNodeRuntimeData>(nodes)
            };
        }

        public void Restore(StageRunContext context, StageRouteSaveData saveData)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            nodes.Clear();
            nodeByUid.Clear();

            if (saveData != null && saveData.generatedNodes != null)
            {
                nodes.AddRange(saveData.generatedNodes);
                RebindDefinitions();
                for (int i = 0; i < nodes.Count; i++)
                    nodeByUid[nodes[i].NodeUid] = nodes[i];
                currentNodeUid = saveData.currentNodeUid;
            }

            StageNodeRuntimeData current = GetCurrentNode();
            isRunCompleted = current != null && current.IsCompleted && current.ChildNodeIds.Count == 0;
        }

        private void GenerateRoute()
        {
            DagStageRouteConfiguration routeConfig = context.RouteConfiguration as DagStageRouteConfiguration;
            if (routeConfig == null || routeConfig.StartNode == null || routeConfig.FinalNode == null)
                return;

            int finalDepth = Mathf.Max(2, routeConfig.FinalDepth);
            Vector2Int range = routeConfig.NodesPerDepthRange;
            int minNodes = Mathf.Max(1, Mathf.Min(range.x, range.y));
            int maxNodes = Mathf.Max(minNodes, Mathf.Max(range.x, range.y));
            int maxOutgoing = Mathf.Max(1, routeConfig.MaxOutgoingBranches);
            System.Random random = new System.Random(context.Seed);

            StageNodeRuntimeData start = AddNode("start", StageManager.StartStageNumber, 0, 0, routeConfig.StartNode);
            List<List<StageNodeRuntimeData>> depthNodes = new List<List<StageNodeRuntimeData>>
            {
                new List<StageNodeRuntimeData> { start }
            };

            int stageNumber = StageManager.StartStageNumber + 1;
            for (int depth = 1; depth < finalDepth; depth++)
            {
                int count = random.Next(minNodes, maxNodes + 1);
                List<StageNodeRuntimeData> layer = new List<StageNodeRuntimeData>();
                for (int lane = 0; lane < count; lane++)
                {
                    StageNodeDefinition definition = routeConfig.GetRandomMiddleNode(stageNumber);
                    if (definition != null)
                        layer.Add(AddNode($"d{depth}_l{lane}_{stageNumber}", stageNumber, depth, lane, definition));
                    stageNumber++;
                }

                if (layer.Count > 0)
                    depthNodes.Add(layer);
            }

            StageNodeRuntimeData final = AddNode("final", stageNumber, finalDepth, 0, routeConfig.FinalNode);
            depthNodes.Add(new List<StageNodeRuntimeData> { final });

            for (int depth = 0; depth < depthNodes.Count - 1; depth++)
                ConnectLayers(depthNodes[depth], depthNodes[depth + 1], maxOutgoing, random);

            currentNodeUid = start.NodeUid;
        }

        private StageNodeRuntimeData AddNode(string uid, int stageNumber, int depth, int lane, StageNodeDefinition definition)
        {
            StageNodeRuntimeData node = new StageNodeRuntimeData(uid, stageNumber, depth, lane, definition);
            nodes.Add(node);
            nodeByUid[node.NodeUid] = node;
            return node;
        }

        private static void ConnectLayers(IReadOnlyList<StageNodeRuntimeData> previous, IReadOnlyList<StageNodeRuntimeData> next, int maxOutgoing, System.Random random)
        {
            for (int i = 0; i < next.Count; i++)
                Connect(previous[i % previous.Count], next[i]);

            for (int i = 0; i < previous.Count; i++)
            {
                int outgoingCount = Math.Min(next.Count, random.Next(1, maxOutgoing + 1));
                for (int j = 0; j < outgoingCount; j++)
                    Connect(previous[i], next[random.Next(0, next.Count)]);
            }
        }

        private static void Connect(StageNodeRuntimeData parent, StageNodeRuntimeData child)
        {
            parent.AddChild(child.NodeUid);
            child.AddParent(parent.NodeUid);
        }

        private void RebindDefinitions()
        {
            DagStageRouteConfiguration routeConfig = context.RouteConfiguration as DagStageRouteConfiguration;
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
