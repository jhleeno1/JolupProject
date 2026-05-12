using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class StageRewardFlowManagerTests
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
    public void TrySelectReward_CompletesSelectionWhenRewardApplies()
    {
        RewardData reward = CreateReward("reward-success", RewardType.ResourcePlaceholder);

        StageRewardFlowManager flowManager = CreateFlowManager();

        bool selected = flowManager.TrySelectReward(reward);

        Assert.That(selected, Is.True);
        Assert.That(flowManager.IsRewardSelectionCompleted, Is.True);
    }

    [Test]
    public void TrySelectReward_DoesNotCompleteSelectionWhenRewardApplicationFails()
    {
        RewardData reward = CreateReward("reward-blocked", RewardType.IncreaseAttackAll);

        StageRewardFlowManager flowManager = CreateFlowManager(
            getAliveAllies: () => new List<Unit>());

        bool selected = flowManager.TrySelectReward(reward);

        Assert.That(selected, Is.False);
        Assert.That(flowManager.IsRewardSelectionCompleted, Is.False);
    }

    [Test]
    public void ExecuteRewardSelectionNode_AutoAppliesFirstRewardAndCompletesNodeWhenUiIsUnavailable()
    {
        RewardData reward = CreateReward("reward-auto", RewardType.ResourcePlaceholder);
        TestRewardNodeDefinition nodeDefinition = CreateNodeDefinition(fullHealBeforeReward: true);
        nodeDefinition.rewardPool = CreateRewardPool("reward-auto-pool", reward);
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(5, nodeDefinition);

        bool fullHealCalled = false;
        bool nodeCompleted = false;

        StageRewardFlowManager flowManager = CreateFlowManager(
            fullHealLivingAllies: () => fullHealCalled = true,
            completeCurrentNode: () => nodeCompleted = true);

        DrainCoroutine(flowManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData));

        Assert.That(fullHealCalled, Is.True);
        Assert.That(flowManager.IsRewardSelectionCompleted, Is.True);
        Assert.That(nodeCompleted, Is.True);
    }

    [Test]
    public void ExecuteRewardSelectionNode_AutoAppliesFirstApplicableRewardWhenUiIsUnavailable()
    {
        RewardData blockedReward = CreateReward("reward-blocked", RewardType.IncreaseAttackAll);
        RewardData fallbackReward = CreateReward("reward-fallback", RewardType.ResourcePlaceholder);
        TestRewardNodeDefinition nodeDefinition = CreateNodeDefinition(fullHealBeforeReward: false);
        nodeDefinition.rewardPool = CreateRewardPool("reward-fallback-pool", blockedReward, fallbackReward);
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(6, nodeDefinition);

        StageRewardFlowManager flowManager = CreateFlowManager(
            getAliveAllies: () => new List<Unit>());

        DrainCoroutine(flowManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData));

        Assert.That(flowManager.IsRewardSelectionCompleted, Is.True);
    }

    [Test]
    public void ResolveRewardPool_UsesFallbackWhenStageTableDoesNotMatch()
    {
        RewardPoolData fallbackPool = CreateRewardPool("fallback", CreateReward("fallback-reward", RewardType.ResourcePlaceholder));
        StageRewardFlowManager flowManager = CreateFlowManager(
            rewardStageTable: null,
            fallbackRewardPool: fallbackPool);

        RewardPoolData resolved = flowManager.ResolveRewardPool(99);

        Assert.That(resolved, Is.SameAs(fallbackPool));
    }

    [Test]
    public void ApplyReward_IncreaseAttackAllUpdatesOnlyLivingAllies()
    {
        Unit aliveAlly = CreateUnit("alive", isDead: false);
        Unit deadAlly = CreateUnit("dead", isDead: true);
        RewardData reward = CreateReward("attack-up", RewardType.IncreaseAttackAll);
        reward.amount = 2;

        StageRewardFlowManager flowManager = CreateFlowManager(
            getAliveAllies: () => new List<Unit> { aliveAlly });

        RewardApplicationResult result = flowManager.ApplyReward(reward);

        Assert.That(result.CanApply, Is.True);
        Assert.That(aliveAlly.attackPowerBonus, Is.EqualTo(2));
        Assert.That(deadAlly.attackPowerBonus, Is.EqualTo(0));
    }

    [Test]
    public void CanApplyReward_FailsWhenNoLivingAlliesExist()
    {
        RewardData reward = CreateReward("blocked", RewardType.IncreaseDefenseAll);
        StageRewardFlowManager flowManager = CreateFlowManager(
            getAliveAllies: () => new List<Unit>());

        RewardApplicationResult result = flowManager.CanApplyReward(reward);

        Assert.That(result.CanApply, Is.False);
        Assert.That(result.failureReason, Is.EqualTo("No living allies available."));
    }

    private StageRewardFlowManager CreateFlowManager(
        IStageExecutionContext executionContext = null,
        RewardStageTable rewardStageTable = null,
        RewardPoolData fallbackRewardPool = null,
        System.Func<List<Unit>> getAliveAllies = null,
        System.Action fullHealLivingAllies = null,
        System.Func<RewardUIManager> resolveRewardUIManager = null,
        System.Action<string> updateDebugText = null,
        System.Action completeCurrentNode = null)
    {
        return new StageRewardFlowManager(
            executionContext,
            rewardStageTable,
            fallbackRewardPool,
            getAliveAllies ?? (() => new List<Unit>()),
            fullHealLivingAllies ?? (() => { }),
            resolveRewardUIManager ?? (() => null),
            updateDebugText ?? (_ => { }),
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

    private RewardPoolData CreateRewardPool(string assetName, params RewardData[] rewards)
    {
        RewardPoolData rewardPool = CreateScriptable<RewardPoolData>(assetName);
        rewardPool.rewards.AddRange(rewards);
        return rewardPool;
    }

    private Unit CreateUnit(string objectName, bool isDead)
    {
        GameObject unitObject = new GameObject(objectName);
        disposableObjects.Add(unitObject);

        Unit_Player unit = unitObject.AddComponent<Unit_Player>();
        unit.unitName = objectName;
        unit.maxHp = 10;
        unit.currentHp = isDead ? 0 : 10;
        unit.maxFatigue = 5;
        unit.currentFatigue = 5;
        unit.isDead = isDead;
        return unit;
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
        public RewardPoolData rewardPool;

        public override RewardPoolData ResolveRewardPool(IStageExecutionContext executionContext, int stageNumber)
        {
            return rewardPool;
        }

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
