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
        StageRunConfiguration config = CreateLinearConfig(3);
        LinearStageRouteProvider provider = new LinearStageRouteProvider();
        provider.Initialize(new StageRunContext(config, 17));

        StageNodeRuntimeData start = provider.GetCurrentNode();
        StageRouteProgressResult result = provider.CompleteCurrentNode(start.NodeUid);

        Assert.That(start.IsCompleted, Is.True);
        Assert.That(result.State, Is.EqualTo(StageRouteProgressState.EnterCurrentNode));
        Assert.That(provider.GetCurrentNode().StageNumber, Is.EqualTo(2));
    }

    [Test]
    public void LinearProvider_CompletingFinalNodeCompletesRun()
    {
        StageRunConfiguration config = CreateLinearConfig(2);
        LinearStageRouteProvider provider = new LinearStageRouteProvider();
        provider.Initialize(new StageRunContext(config, 17));

        provider.CompleteCurrentNode(provider.GetCurrentNode().NodeUid);
        StageRouteProgressResult result = provider.CompleteCurrentNode(provider.GetCurrentNode().NodeUid);

        Assert.That(result.State, Is.EqualTo(StageRouteProgressState.RunCompleted));
        Assert.That(provider.IsRunCompleted, Is.True);
    }

    [Test]
    public void TutorialProvider_GeneratesSingleNodeAndCompletesRun()
    {
        StageRunConfiguration config = CreateSingleNodeConfig<TutorialStageRouteConfiguration>(StageNodeType.Battle);
        TutorialRouteProvider provider = new TutorialRouteProvider();
        provider.Initialize(new StageRunContext(config, 17));

        StageNodeRuntimeData current = provider.GetCurrentNode();
        StageRouteProgressResult result = provider.CompleteCurrentNode(current.NodeUid);

        Assert.That(provider.GetAllNodes().Count, Is.EqualTo(1));
        Assert.That(current.StageNumber, Is.EqualTo(StageRouteManager.StartStageNumber));
        Assert.That(result.State, Is.EqualTo(StageRouteProgressState.RunCompleted));
        Assert.That(provider.IsRunCompleted, Is.True);
    }

    [Test]
    public void DagProvider_GeneratesDeterministicReachableRoute()
    {
        StageRunConfiguration config = CreateDagConfig();

        DagStageRouteProvider first = new DagStageRouteProvider();
        DagStageRouteProvider second = new DagStageRouteProvider();

        first.Initialize(new StageRunContext(config, 123));
        second.Initialize(new StageRunContext(config, 123));

        Assert.That(first.GetAllNodes().Count, Is.EqualTo(second.GetAllNodes().Count));
        for (int i = 0; i < first.GetAllNodes().Count; i++)
        {
            Assert.That(first.GetAllNodes()[i].NodeUid, Is.EqualTo(second.GetAllNodes()[i].NodeUid));
            Assert.That(first.GetAllNodes()[i].ChildNodeIds, Is.EqualTo(second.GetAllNodes()[i].ChildNodeIds));
        }

        foreach (StageNodeRuntimeData node in first.GetAllNodes())
        {
            if (node.NodeUid != "start")
                Assert.That(node.ParentNodeIds, Is.Not.Empty, node.NodeUid);
            if (node.NodeUid != "final")
                Assert.That(node.ChildNodeIds, Is.Not.Empty, node.NodeUid);
        }
    }

    [Test]
    public void DagProvider_OnlyCurrentCompletedChildrenAreSelectable()
    {
        StageRunConfiguration config = CreateDagConfig();

        DagStageRouteProvider provider = new DagStageRouteProvider();
        provider.Initialize(new StageRunContext(config, 123));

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
            if (node.Depth > choices[0].Node.Depth && node.NodeUid != "final")
            {
                lockedNode = node;
                break;
            }
        }

        Assert.That(lockedNode, Is.Not.Null);
        Assert.That(choiceProvider.ChooseRoute(lockedNode.NodeUid).State, Is.EqualTo(StageRouteProgressState.None));
    }

    private StageRunConfiguration CreateLinearConfig(int nodeCount)
    {
        LinearStageRouteConfiguration routeConfig = ScriptableObject.CreateInstance<LinearStageRouteConfiguration>();
        disposableObjects.Add(routeConfig);

        List<StageNodeDefinition> nodes = new List<StageNodeDefinition>();
        for (int i = 0; i < nodeCount; i++)
            nodes.Add(CreateNode("linear_" + i, StageNodeType.Battle));

        SetPrivateField(routeConfig, "nodes", nodes);
        return CreateRunConfig(routeConfig);
    }

    private StageRunConfiguration CreateSingleNodeConfig<T>(StageNodeType nodeType) where T : SingleNodeStageRouteConfiguration
    {
        T routeConfig = ScriptableObject.CreateInstance<T>();
        disposableObjects.Add(routeConfig);
        SetPrivateField(routeConfig, "node", CreateNode("single_node", nodeType));
        return CreateRunConfig(routeConfig);
    }

    private StageRunConfiguration CreateDagConfig()
    {
        DagStageRouteConfiguration routeConfig = ScriptableObject.CreateInstance<DagStageRouteConfiguration>();
        disposableObjects.Add(routeConfig);

        SetPrivateField(routeConfig, "startNode", CreateNode("start", StageNodeType.Start));
        SetPrivateField(routeConfig, "finalNode", CreateNode("final", StageNodeType.Boss));
        SetPrivateField(routeConfig, "finalDepth", 3);
        SetPrivateField(routeConfig, "nodesPerDepthRange", new Vector2Int(2, 2));
        SetPrivateField(routeConfig, "maxOutgoingBranches", 2);

        List<WeightedStageNodeEntry> entries = new List<WeightedStageNodeEntry>
        {
            new WeightedStageNodeEntry
            {
                nodeDefinition = CreateNode("battle", StageNodeType.Battle),
                weight = 1,
                minStage = 1,
                maxStage = 99
            }
        };
        SetPrivateField(routeConfig, "middleNodeEntries", entries);

        return CreateRunConfig(routeConfig);
    }

    private StageRunConfiguration CreateRunConfig(StageRouteConfiguration routeConfiguration)
    {
        StageRunConfiguration config = ScriptableObject.CreateInstance<StageRunConfiguration>();
        disposableObjects.Add(config);
        SetPrivateField(config, "routeConfiguration", routeConfiguration);
        return config;
    }

    private StageNodeDefinition CreateNode(string nodeId, StageNodeType nodeType)
    {
        TestStageNodeDefinition definition = ScriptableObject.CreateInstance<TestStageNodeDefinition>();
        disposableObjects.Add(definition);
        definition.name = nodeId;
        SetPrivateField(definition, "nodeId", nodeId);
        SetPrivateField(definition, "displayName", nodeId);
        SetPrivateField(definition, "nodeType", nodeType);
        return definition;
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        System.Type currentType = target.GetType();
        while (currentType != null)
        {
            FieldInfo field = currentType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }

            currentType = currentType.BaseType;
        }

        Assert.Fail($"Missing field: {fieldName}");
    }

    private class TestStageNodeDefinition : StageNodeDefinition
    {
    }
}
