using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class StageRewardFlowManagerTests
{
    private readonly List<UnityEngine.Object> disposableObjects = new List<UnityEngine.Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < disposableObjects.Count; i++)
        {
            if (disposableObjects[i] != null)
                UnityEngine.Object.DestroyImmediate(disposableObjects[i]);
        }

        disposableObjects.Clear();
    }

    [Test]
    public void TrySelectReward_CompletesSelectionWhenRewardApplies()
    {
        RewardData reward = CreateReward("reward-success", RewardType.ResourcePlaceholder);
        int applyCallCount = 0;

        StageRewardFlowManager flowManager = CreateFlowManager(
            applyReward: _ =>
            {
                applyCallCount++;
                return RewardApplicationResult.Success();
            });

        bool selected = flowManager.TrySelectReward(reward);

        Assert.That(selected, Is.True);
        Assert.That(applyCallCount, Is.EqualTo(1));
        Assert.That(flowManager.IsRewardSelectionCompleted, Is.True);
    }

    [Test]
    public void TrySelectReward_DoesNotCompleteSelectionWhenRewardApplicationFails()
    {
        RewardData reward = CreateReward("reward-blocked", RewardType.IncreaseAttackAll);
        int applyCallCount = 0;

        StageRewardFlowManager flowManager = CreateFlowManager(
            applyReward: _ =>
            {
                applyCallCount++;
                return RewardApplicationResult.Failure("No living allies available.");
            });

        bool selected = flowManager.TrySelectReward(reward);

        Assert.That(selected, Is.False);
        Assert.That(applyCallCount, Is.EqualTo(1));
        Assert.That(flowManager.IsRewardSelectionCompleted, Is.False);
    }

    [Test]
    public void ExecuteRewardSelectionNode_AutoAppliesFirstRewardAndCompletesNodeWhenUiIsUnavailable()
    {
        RewardData reward = CreateReward("reward-auto", RewardType.ResourcePlaceholder);
        TestRewardNodeDefinition nodeDefinition = CreateNodeDefinition(fullHealBeforeReward: true);
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(5, nodeDefinition);

        bool fullHealCalled = false;
        bool nodeCompleted = false;
        int applyCallCount = 0;

        StageRewardFlowManager flowManager = CreateFlowManager(
            generateRewardOptions: (_, _) => new List<RewardData> { reward },
            fullHealLivingAllies: () => fullHealCalled = true,
            applyReward: _ =>
            {
                applyCallCount++;
                return RewardApplicationResult.Success();
            },
            completeCurrentNode: () => nodeCompleted = true);

        DrainCoroutine(flowManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData));

        Assert.That(fullHealCalled, Is.True);
        Assert.That(applyCallCount, Is.EqualTo(1));
        Assert.That(flowManager.IsRewardSelectionCompleted, Is.True);
        Assert.That(nodeCompleted, Is.True);
    }

    private StageRewardFlowManager CreateFlowManager(
        Func<RewardData, RewardApplicationResult> applyReward = null,
        Func<StageNodeDefinition, int, List<RewardData>> generateRewardOptions = null,
        System.Action fullHealLivingAllies = null,
        System.Action completeCurrentNode = null)
    {
        return new StageRewardFlowManager(
            () => null,
            applyReward ?? (_ => RewardApplicationResult.Success()),
            generateRewardOptions ?? ((_, _) => new List<RewardData>()),
            fullHealLivingAllies ?? (() => { }),
            _ => { },
            completeCurrentNode ?? (() => { }));
    }

    private RewardData CreateReward(string assetName, RewardType rewardType)
    {
        RewardData reward = CreateScriptable<RewardData>(assetName);
        reward.rewardType = rewardType;
        reward.title = assetName;
        reward.amount = 3;
        return reward;
    }

    private TestRewardNodeDefinition CreateNodeDefinition(bool fullHealBeforeReward)
    {
        TestRewardNodeDefinition nodeDefinition = CreateScriptable<TestRewardNodeDefinition>("reward-node");
        nodeDefinition.popupTitle = "Reward";
        nodeDefinition.popupMessage = "Choose one reward.";
        nodeDefinition.fullHealBeforeReward = fullHealBeforeReward;
        return nodeDefinition;
    }

    private T CreateScriptable<T>(string assetName) where T : ScriptableObject
    {
        T instance = ScriptableObject.CreateInstance<T>();
        instance.name = assetName;
        disposableObjects.Add(instance);
        return instance;
    }

    private static void DrainCoroutine(IEnumerator routine)
    {
        int guard = 0;
        while (routine.MoveNext())
        {
            guard++;
            Assert.That(guard, Is.LessThan(16), "Coroutine did not complete in the expected fallback path.");
        }
    }

    private class TestRewardNodeDefinition : StageNodeDefinition
    {
        public string popupTitle;
        public string popupMessage;
        public bool fullHealBeforeReward;

        public override string ResolvePopupTitle()
        {
            return popupTitle;
        }

        public override string ResolvePopupMessage()
        {
            return popupMessage;
        }

        public override bool ShouldFullHealAlliesBeforeReward()
        {
            return fullHealBeforeReward;
        }
    }
}
