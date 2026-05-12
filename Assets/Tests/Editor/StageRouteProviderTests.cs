using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class StageRouteProviderTests
{
    private readonly List<Object> disposableObjects = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < disposableObjects.Count; i++)
        {
            if (disposableObjects[i] != null)
                Object.DestroyImmediate(disposableObjects[i]);
        }

        disposableObjects.Clear();
    }

    [Test]
    public void LinearProvider_CompletingCurrentNodeMovesToNextNode()
    {
        StageRunConfiguration config = CreateConfig(StageRouteMode.Linear, finalStageNumber: 3);
        LinearStageRouteProvider provider = new LinearStageRouteProvider();
        provider.Initialize(new StageRunContext(config, 17, new TestDefinitionResolver()));

        StageNodeRuntimeData start = provider.GetCurrentNode();
        StageRouteProgressResult result = provider.CompleteCurrentNode(start.NodeUid);

        Assert.That(start.IsCompleted, Is.True);
        Assert.That(result.State, Is.EqualTo(StageRouteProgressState.EnterCurrentNode));
        Assert.That(provider.GetCurrentNode().StageNumber, Is.EqualTo(2));
    }

    [Test]
    public void LinearProvider_CompletingFinalNodeCompletesRun()
    {
        StageRunConfiguration config = CreateConfig(StageRouteMode.Linear, finalStageNumber: 2);
        LinearStageRouteProvider provider = new LinearStageRouteProvider();
        provider.Initialize(new StageRunContext(config, 17, new TestDefinitionResolver()));

        provider.CompleteCurrentNode(provider.GetCurrentNode().NodeUid);
        StageRouteProgressResult result = provider.CompleteCurrentNode(provider.GetCurrentNode().NodeUid);

        Assert.That(result.State, Is.EqualTo(StageRouteProgressState.RunCompleted));
        Assert.That(provider.IsRunCompleted, Is.True);
    }

    [Test]
    public void DagProvider_GeneratesDeterministicReachableRoute()
    {
        StageRunConfiguration config = CreateConfig(StageRouteMode.Dag, finalStageNumber: 5);
        config.finalDepth = 3;
        config.nodesPerDepthRange = new Vector2Int(2, 2);
        config.maxOutgoingBranches = 2;

        DagStageRouteProvider first = new DagStageRouteProvider();
        DagStageRouteProvider second = new DagStageRouteProvider();
        TestDefinitionResolver resolver = new TestDefinitionResolver();

        first.Initialize(new StageRunContext(config, 123, resolver));
        second.Initialize(new StageRunContext(config, 123, resolver));

        Assert.That(first.GetAllNodes().Count, Is.EqualTo(second.GetAllNodes().Count));
        for (int i = 0; i < first.GetAllNodes().Count; i++)
        {
            Assert.That(first.GetAllNodes()[i].NodeUid, Is.EqualTo(second.GetAllNodes()[i].NodeUid));
            Assert.That(first.GetAllNodes()[i].ChildNodeIds, Is.EqualTo(second.GetAllNodes()[i].ChildNodeIds));
        }

        foreach (StageNodeRuntimeData node in first.GetAllNodes())
        {
            if (node.NodeType != StageNodeType.Start)
                Assert.That(node.ParentNodeIds, Is.Not.Empty, node.NodeUid);
            if (node.NodeType != StageNodeType.Boss)
                Assert.That(node.ChildNodeIds, Is.Not.Empty, node.NodeUid);
        }
    }

    [Test]
    public void DagProvider_OnlyCurrentCompletedChildrenAreSelectable()
    {
        StageRunConfiguration config = CreateConfig(StageRouteMode.Dag, finalStageNumber: 5);
        config.finalDepth = 3;
        config.nodesPerDepthRange = new Vector2Int(2, 2);

        DagStageRouteProvider provider = new DagStageRouteProvider();
        provider.Initialize(new StageRunContext(config, 123, new TestDefinitionResolver()));

        StageNodeRuntimeData start = provider.GetCurrentNode();
        IStageRouteChoiceProvider choiceProvider = provider;
        Assert.That(choiceProvider.GetAvailableChoices(), Is.Empty);

        StageRouteProgressResult completedResult = provider.CompleteCurrentNode(start.NodeUid);
        IReadOnlyList<StageRouteChoice> choices = choiceProvider.GetAvailableChoices();

        Assert.That(completedResult.State, Is.EqualTo(StageRouteProgressState.AwaitingRouteInput));
        Assert.That(choices, Is.Not.Empty);
        Assert.That(choiceProvider.ChooseRoute(choices[0].ChoiceId).State, Is.EqualTo(StageRouteProgressState.EnterCurrentNode));

        StageNodeRuntimeData lockedNode = null;
        foreach (StageNodeRuntimeData node in provider.GetAllNodes())
        {
            if (node.Depth > choices[0].Node.Depth && node.NodeType != StageNodeType.Boss)
            {
                lockedNode = node;
                break;
            }
        }

        Assert.That(lockedNode, Is.Not.Null);
        Assert.That(choiceProvider.ChooseRoute(lockedNode.NodeUid).State, Is.EqualTo(StageRouteProgressState.None));
    }

    private StageRunConfiguration CreateConfig(StageRouteMode routeMode, int finalStageNumber)
    {
        StageRunConfiguration config = ScriptableObject.CreateInstance<StageRunConfiguration>();
        config.routeMode = routeMode;
        config.finalStageNumber = finalStageNumber;
        disposableObjects.Add(config);
        return config;
    }

    private class TestDefinitionResolver : IStageNodeDefinitionResolver
    {
        public StageNodeDefinition ResolveStartNodeDefinition()
        {
            return CreateNode("start", StageNodeType.Start);
        }

        public StageNodeDefinition ResolveMiddleNodeDefinition(int stageNumber)
        {
            return CreateNode("battle_" + stageNumber, StageNodeType.Battle);
        }

        public StageNodeDefinition ResolveBossNodeDefinition()
        {
            return CreateNode("boss", StageNodeType.Boss);
        }

        private static StageNodeDefinition CreateNode(string nodeId, StageNodeType nodeType)
        {
            TestStageNodeDefinition definition = ScriptableObject.CreateInstance<TestStageNodeDefinition>();
            definition.name = nodeId;
            SetPrivateField(definition, "nodeId", nodeId);
            SetPrivateField(definition, "displayName", nodeId);
            SetPrivateField(definition, "nodeType", nodeType);
            return definition;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = typeof(StageNodeDefinition).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
            field.SetValue(target, value);
        }
    }

    private class TestStageNodeDefinition : StageNodeDefinition
    {
    }
}
