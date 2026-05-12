using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class StageManagerFacadeTests
{
    [Test]
    public void RewardExecutor_ResolvesFallbackRewardPoolFromService()
    {
        GameObject stageManagerObject = new GameObject("StageManagerFacadeTests-StageManager");
        StageManager stageManager = stageManagerObject.AddComponent<StageManager>();
        RewardPoolData fallbackPool = ScriptableObject.CreateInstance<RewardPoolData>();

        SetPrivateField(stageManager, "fallbackRewardPool", fallbackPool);

        RewardPoolData resolved = stageManager.GetService<IStageRewardExecutor>().ResolveRewardPool(12);

        Assert.That(resolved, Is.SameAs(fallbackPool));
        Object.DestroyImmediate(fallbackPool);
        Object.DestroyImmediate(stageManagerObject);
    }

    [Test]
    public void AutoAdvanceBehaviour_FullHealsLivingAlliesBeforeCompleting()
    {
        GameObject stageManagerObject = new GameObject("StageManagerFacadeTests-StageManager");
        GameObject battleManagerObject = new GameObject("StageManagerFacadeTests-BattleManager");
        StageManager stageManager = stageManagerObject.AddComponent<StageManager>();
        BattleManager battleManager = battleManagerObject.AddComponent<BattleManager>();
        battleManager.field = new BattleField();

        Unit_Player ally = new GameObject("Ally").AddComponent<Unit_Player>();
        ally.maxHp = 10;
        ally.currentHp = 2;
        ally.maxFatigue = 6;
        ally.currentFatigue = 0;
        battleManager.field.allies.Add(ally);

        TestAutoAdvanceNodeDefinition nodeDefinition = ScriptableObject.CreateInstance<TestAutoAdvanceNodeDefinition>();
        AutoAdvanceStageNodeBehaviour behaviour = ScriptableObject.CreateInstance<AutoAdvanceStageNodeBehaviour>();
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(8, nodeDefinition);

        DrainCoroutine(behaviour.Execute(stageManager, nodeDefinition, nodeData));

        Assert.That(ally.currentHp, Is.EqualTo(10));
        Assert.That(ally.currentFatigue, Is.EqualTo(6));

        Object.DestroyImmediate(nodeDefinition);
        Object.DestroyImmediate(behaviour);
        Object.DestroyImmediate(ally.gameObject);
        Object.DestroyImmediate(battleManagerObject);
        Object.DestroyImmediate(stageManagerObject);
    }

    private static void DrainCoroutine(IEnumerator routine)
    {
        int guard = 0;
        while (routine.MoveNext())
        {
            guard++;
            Assert.That(guard, Is.LessThan(16));
        }
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
        field.SetValue(target, value);
    }

    private class TestAutoAdvanceNodeDefinition : StageNodeDefinition
    {
        public override bool ShouldFullHealAlliesOnEnter()
        {
            return true;
        }

        public override float ResolveAutoAdvanceDelay()
        {
            return 0f;
        }
    }
}
