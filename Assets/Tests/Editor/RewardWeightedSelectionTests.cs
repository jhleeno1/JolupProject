using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class RewardWeightedSelectionTests
{
    public static void RunAll()
    {
        RewardWeightedSelectionTests tests = new RewardWeightedSelectionTests();
        tests.GenerateRandomRewardOptions_DoesNotSelectZeroWeightRewards();
        tests.GenerateRandomRewardOptions_SelectsRewardsWithoutDuplicates();
        tests.GenerateRandomRewardOptions_UsesLegacyRewardsWhenWeightedRewardsAreEmpty();
    }

    [Test]
    public void GenerateRandomRewardOptions_DoesNotSelectZeroWeightRewards()
    {
        object zeroWeightReward = CreateReward("ZeroWeightReward");
        object selectableReward = CreateReward("SelectableReward");
        object pool = CreateRewardPool(1);
        AddWeightedReward(pool, zeroWeightReward, 0);
        AddWeightedReward(pool, selectableReward, 1);

        List<object> rewards = GenerateRewards(pool);

        Assert.That(rewards, Is.EquivalentTo(new[] { selectableReward }));
    }

    [Test]
    public void GenerateRandomRewardOptions_SelectsRewardsWithoutDuplicates()
    {
        object firstReward = CreateReward("FirstReward");
        object secondReward = CreateReward("SecondReward");
        object pool = CreateRewardPool(2);
        AddWeightedReward(pool, firstReward, 1);
        AddWeightedReward(pool, firstReward, 1);
        AddWeightedReward(pool, secondReward, 1);

        List<object> rewards = GenerateRewards(pool);

        Assert.That(rewards.Count, Is.EqualTo(2));
        Assert.That(new HashSet<object>(rewards).Count, Is.EqualTo(2));
    }

    [Test]
    public void GenerateRandomRewardOptions_UsesLegacyRewardsWhenWeightedRewardsAreEmpty()
    {
        object legacyReward = CreateReward("LegacyReward");
        object pool = CreateRewardPool(1);
        AddLegacyReward(pool, legacyReward);

        List<object> rewards = GenerateRewards(pool);

        Assert.That(rewards, Is.EquivalentTo(new[] { legacyReward }));
    }

    private static object CreateReward(string rewardName)
    {
        Type rewardDataType = GetGameType("RewardData");
        ScriptableObject rewardData = ScriptableObject.CreateInstance(rewardDataType);
        rewardData.name = rewardName;
        rewardDataType.GetField("title").SetValue(rewardData, rewardName);

        FieldInfo rewardTypeField = rewardDataType.GetField("rewardType");
        rewardTypeField.SetValue(rewardData, System.Enum.Parse(rewardTypeField.FieldType, "ResourcePlaceholder"));
        return rewardData;
    }

    private static object CreateRewardPool(int drawCount)
    {
        Type rewardPoolType = GetGameType("RewardPoolData");
        ScriptableObject pool = ScriptableObject.CreateInstance(rewardPoolType);
        rewardPoolType.GetField("drawCount").SetValue(pool, drawCount);
        return pool;
    }

    private static void AddWeightedReward(object pool, object reward, int weight)
    {
        Type weightedRewardEntryType = GetGameType("WeightedRewardEntry");
        object entry = System.Activator.CreateInstance(weightedRewardEntryType, reward, weight);
        System.Collections.IList weightedRewards = GetList(pool, "weightedRewards");
        weightedRewards.Add(entry);
    }

    private static void AddLegacyReward(object pool, object reward)
    {
        System.Collections.IList rewards = GetList(pool, "rewards");
        rewards.Add(reward);
    }

    private static List<object> GenerateRewards(object pool)
    {
        Type executorType = GetGameType("StageRewardExecutor");
        object executor = System.Activator.CreateInstance(executorType, null, null, pool, null, null, null, null, null);

        Type nodeType = GetGameType("RewardSelectionStageNodeDefinition");
        ScriptableObject nodeDefinition = ScriptableObject.CreateInstance(nodeType);
        FieldInfo rewardPoolOverride = nodeType.GetField("rewardPoolOverride", BindingFlags.Instance | BindingFlags.NonPublic);
        rewardPoolOverride.SetValue(nodeDefinition, pool);

        MethodInfo generateMethod = executorType.GetMethod("GenerateRandomRewardOptions");
        object generatedRewards = generateMethod.Invoke(executor, new object[] { nodeDefinition, 1 });
        return ((System.Collections.IEnumerable)generatedRewards).Cast<object>().ToList();
    }

    private static System.Collections.IList GetList(object instance, string fieldName)
    {
        object list = instance.GetType().GetField(fieldName).GetValue(instance);
        return (System.Collections.IList)list;
    }

    private static Type GetGameType(string typeName)
    {
        Assembly gameAssembly = System.AppDomain.CurrentDomain.GetAssemblies()
            .First(assembly => assembly.GetName().Name == "Assembly-CSharp");
        return gameAssembly.GetType(typeName, true);
    }
}
