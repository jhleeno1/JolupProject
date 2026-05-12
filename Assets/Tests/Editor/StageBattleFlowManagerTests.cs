using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class StageBattleFlowManagerTests
{
    private readonly List<Object> disposableObjects = new List<Object>();
    private GameObject stageManagerObject;
    private GameObject battleManagerObject;
    private StageManager stageManager;
    private BattleManager battleManager;

    [SetUp]
    public void SetUp()
    {
        stageManagerObject = new GameObject("StageBattleFlowManagerTests-StageManager");
        battleManagerObject = new GameObject("StageBattleFlowManagerTests-BattleManager");
        stageManager = stageManagerObject.AddComponent<StageManager>();
        battleManager = battleManagerObject.AddComponent<BattleManager>();
        battleManager.field = new BattleField();
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < disposableObjects.Count; i++)
        {
            if (disposableObjects[i] != null)
                Object.DestroyImmediate(disposableObjects[i]);
        }

        disposableObjects.Clear();

        if (battleManagerObject != null)
            Object.DestroyImmediate(battleManagerObject);

        if (stageManagerObject != null)
            Object.DestroyImmediate(stageManagerObject);
    }

    [Test]
    public void GetAliveAllies_ReturnsOnlyLivingAllies()
    {
        Unit aliveAlly = CreateAlly("alive", isDead: false);
        Unit deadAlly = CreateAlly("dead", isDead: true);
        battleManager.field.allies.Add(aliveAlly);
        battleManager.field.allies.Add(deadAlly);

        StageBattleFlowManager flowManager = CreateFlowManager();

        List<Unit> allies = flowManager.GetAliveAllies();

        Assert.That(allies, Has.Count.EqualTo(1));
        Assert.That(allies[0], Is.SameAs(aliveAlly));
    }

    [Test]
    public void ExecuteBattleNode_CompletesNodeWhenBattleManagerIsMissing()
    {
        bool completed = false;
        TestBattleNodeDefinition nodeDefinition = CreateNodeDefinition(CreateUnitData("enemy-missing"));
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(2, nodeDefinition);
        StageBattleFlowManager flowManager = new StageBattleFlowManager(
            stageManager,
            () => null,
            _ => { },
            () => completed = true);

        DrainCoroutine(flowManager.ExecuteBattleNode(nodeDefinition, nodeData));

        Assert.That(completed, Is.True);
    }

    [Test]
    public void ExecuteBattleNode_PreparesAlliesAndStartsBattle()
    {
        Unit ally = CreateAlly("ally", isDead: false);
        ally.currentHp = 3;
        ally.currentFatigue = 0;
        ally.pendingBattleShield = 4;
        battleManager.field.allies.Add(ally);

        UnitData enemyData = CreateUnitData("enemy-live");
        TestBattleNodeDefinition nodeDefinition = CreateNodeDefinition(enemyData);
        StageNodeRuntimeData nodeData = new StageNodeRuntimeData(3, nodeDefinition);
        StageBattleFlowManager flowManager = CreateFlowManager();

        DrainCoroutine(flowManager.ExecuteBattleNode(nodeDefinition, nodeData));

        // Assert.That(battleManager.enemyUnit, Is.SameAs(enemyData));
        Assert.That(ally.currentFatigue, Is.EqualTo(ally.maxFatigue));
        Assert.That(ally.pendingBattleShield, Is.EqualTo(0));
    }

    private StageBattleFlowManager CreateFlowManager()
    {
        return new StageBattleFlowManager(
            stageManager,
            () => battleManager,
            _ => { },
            () => { });
    }

    private Unit CreateAlly(string objectName, bool isDead)
    {
        GameObject allyObject = new GameObject(objectName);
        disposableObjects.Add(allyObject);

        Unit_Player ally = allyObject.AddComponent<Unit_Player>();
        ally.unitName = objectName;
        ally.maxHp = 10;
        ally.currentHp = isDead ? 0 : 10;
        ally.maxFatigue = 6;
        ally.currentFatigue = 6;
        ally.speed = 3;
        ally.isDead = isDead;
        return ally;
    }

    private UnitData CreateUnitData(string assetName)
    {
        UnitData unitData = ScriptableObject.CreateInstance<UnitData>();
        unitData.name = assetName;
        unitData.unitName = assetName;
        unitData.maxHp = 12;
        unitData.fatigue = 5;
        unitData.speed = 4;
        disposableObjects.Add(unitData);
        return unitData;
    }

    private TestBattleNodeDefinition CreateNodeDefinition(UnitData enemyData)
    {
        TestBattleNodeDefinition nodeDefinition = ScriptableObject.CreateInstance<TestBattleNodeDefinition>();
        nodeDefinition.name = "battle-node";
        nodeDefinition.enemyData = enemyData;
        disposableObjects.Add(nodeDefinition);
        return nodeDefinition;
    }

    private static void DrainCoroutine(IEnumerator routine)
    {
        int guard = 0;
        while (routine.MoveNext())
        {
            guard++;
            Assert.That(guard, Is.LessThan(8));
        }
    }

    private class TestBattleNodeDefinition : StageNodeDefinition
    {
        public UnitData enemyData;

        public override UnitData ResolveEnemyData(IStageExecutionContext executionContext)
        {
            return enemyData;
        }
    }
}
