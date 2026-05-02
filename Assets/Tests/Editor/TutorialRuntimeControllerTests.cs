using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 설정 기반 튜토리얼 런타임이 고정 전투 구성, 행동 제한, 완료 단계를 적용하는지 검증합니다.
/// </summary>
public class TutorialRuntimeControllerTests
{
    private readonly List<Object> disposableObjects = new List<Object>();
    private GameObject battleManagerObject;
    private GameObject controllerObject;
    private BattleManager battleManager;
    private TutorialRuntimeController controller;

    /// <summary>
    /// 각 튜토리얼 테스트에서 사용할 전투 런타임을 생성합니다.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        ActionSelectionPolicy.Clear();

        battleManagerObject = new GameObject("TutorialRuntimeControllerTests-BattleManager");
        controllerObject = new GameObject("TutorialRuntimeControllerTests-Controller");
        battleManager = battleManagerObject.AddComponent<BattleManager>();
        battleManager.field = new BattleField();
        controller = controllerObject.AddComponent<TutorialRuntimeController>();
    }

    /// <summary>
    /// 각 테스트 후 런타임 오브젝트와 공용 규칙을 정리합니다.
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        ActionSelectionPolicy.Clear();

        foreach (Object disposableObject in disposableObjects)
        {
            if (disposableObject != null)
                Object.DestroyImmediate(disposableObject);
        }

        disposableObjects.Clear();

        if (controllerObject != null)
            Object.DestroyImmediate(controllerObject);

        if (battleManagerObject != null)
            Object.DestroyImmediate(battleManagerObject);
    }

    /// <summary>
    /// 튜토리얼 시작 시 설정된 플레이어, 적, 덱 데이터가 적용되는지 확인합니다.
    /// </summary>
    [Test]
    public void StartTutorial_AppliesFixedUnitsAndDeck()
    {
        Action attack = CreateAction("guided-attack", ActionType.Attack);
        Action defense = CreateAction("guided-defense", ActionType.Defend);
        UnitData playerData = CreateUnitData("guided-player", attack, defense);
        UnitData enemyData = CreateUnitData("guided-enemy", attack, defense);
        TutorialDefinition definition = CreateDefinition(playerData, enemyData, attack);
        definition.overridePlayerDeck = true;
        definition.fixedAttackActions.Add(attack);
        definition.fixedDefenseActions.Add(defense);

        controller.StartTutorial(definition);

        Assert.That(battleManager.field.allies, Has.Count.EqualTo(1));
        Assert.That(battleManager.field.enemies, Has.Count.EqualTo(1));
        Assert.That(battleManager.field.allies[0].unitName, Is.EqualTo("guided-player"));
        Assert.That(battleManager.field.enemies[0].unitName, Is.EqualTo("guided-enemy"));
        Assert.That(battleManager.field.allies[0].attackActions, Has.Count.EqualTo(1));
        Assert.That(battleManager.field.allies[0].defenseActions, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// 행동 선택이 현재 안내 단계의 허용 목록을 따르는지 확인합니다.
    /// </summary>
    [Test]
    public void EquipAction_UsesCurrentStepAllowList()
    {
        Action allowedAttack = CreateAction("allowed", ActionType.Attack);
        Action blockedAttack = CreateAction("blocked", ActionType.Attack);
        UnitData playerData = CreateUnitData("player", allowedAttack, null);
        UnitData enemyData = CreateUnitData("enemy", allowedAttack, null);
        TutorialDefinition definition = CreateDefinition(playerData, enemyData, allowedAttack);

        controller.StartTutorial(definition);
        Unit player = battleManager.field.allies[0];

        bool accepted = player.EquipAction(new DeckAction(allowedAttack));
        bool rejected = player.EquipAction(new DeckAction(blockedAttack));

        Assert.That(accepted, Is.True);
        Assert.That(rejected, Is.False);
        Assert.That(player.plannedAttackActions, Has.Count.EqualTo(1));
        Assert.That(player.plannedAttackActions[0].baseAction, Is.SameAs(allowedAttack));
    }

    /// <summary>
    /// 필수 행동 계획을 준비한 뒤 실행 확정이 승인되는지 확인합니다.
    /// </summary>
    [Test]
    public void ConfirmPlayerAction_RequiresConfiguredPlan()
    {
        Action requiredAttack = CreateAction("required", ActionType.Attack);
        UnitData playerData = CreateUnitData("player", requiredAttack, null);
        UnitData enemyData = CreateUnitData("enemy", requiredAttack, null);
        TutorialDefinition definition = CreateDefinition(playerData, enemyData, requiredAttack);

        controller.StartTutorial(definition);
        Unit player = battleManager.field.allies[0];
        Unit enemy = battleManager.field.enemies[0];

        bool beforePlanning = controller.CanConfirmPlayerAction(player, enemy, true);
        player.EquipAction(new DeckAction(requiredAttack));
        bool afterPlanning = controller.CanConfirmPlayerAction(player, enemy, true);

        Assert.That(beforePlanning, Is.False);
        Assert.That(afterPlanning, Is.True);
    }

    /// <summary>
    /// 완료 단계에 도달하면 튜토리얼 완료 이벤트가 발생하는지 확인합니다.
    /// </summary>
    [Test]
    public void CompleteStep_CompletesTutorial()
    {
        Action requiredAttack = CreateAction("required", ActionType.Attack);
        UnitData playerData = CreateUnitData("player", requiredAttack, null);
        UnitData enemyData = CreateUnitData("enemy", requiredAttack, null);
        TutorialDefinition definition = CreateDefinition(playerData, enemyData, requiredAttack);
        definition.steps[0].advanceOnValidConfirmation = true;
        definition.steps.Add(new TutorialStepDefinition { stepType = TutorialStepType.Complete });
        bool completed = false;
        controller.OnTutorialCompleted += () => completed = true;

        controller.StartTutorial(definition);
        Unit player = battleManager.field.allies[0];
        player.EquipAction(new DeckAction(requiredAttack));

        controller.CanConfirmPlayerAction(player, battleManager.field.enemies[0], true);
        InvokePrivatePlayerActionCompleted(controller);

        Assert.That(completed, Is.True);
        Assert.That(controller.IsRunning, Is.False);
    }

    /// <summary>
    /// 행동 계획 단계 하나를 가진 튜토리얼 설정을 생성합니다.
    /// </summary>
    private TutorialDefinition CreateDefinition(UnitData playerData, UnitData enemyData, Action requiredAttack)
    {
        TutorialDefinition definition = ScriptableObject.CreateInstance<TutorialDefinition>();
        definition.playerUnitData = playerData;
        definition.initialEnemyData = enemyData;
        definition.startBattleImmediately = false;
        definition.steps.Add(new TutorialStepDefinition
        {
            stepType = TutorialStepType.ActionGuide,
            guideKey = "action-guide",
            restrictActionsToAllowed = true,
            allowedActions = new List<Action> { requiredAttack },
            requiredPlannedActions = new List<Action> { requiredAttack },
            minimumPlannedActionCount = 1,
            maximumPlannedActionCount = 1
        });
        disposableObjects.Add(definition);
        return definition;
    }

    /// <summary>
    /// 테스트 런타임 생성에 사용할 유닛 데이터를 생성합니다.
    /// </summary>
    private UnitData CreateUnitData(string unitName, Action attack, Action defense)
    {
        UnitData unitData = ScriptableObject.CreateInstance<UnitData>();
        unitData.unitName = unitName;
        unitData.maxHp = 10;
        unitData.fatigue = 5;
        unitData.speed = 3;

        if (attack != null)
            unitData.attackActions.Add(attack);

        if (defense != null)
            unitData.defenseActions.Add(defense);

        disposableObjects.Add(unitData);
        return unitData;
    }

    /// <summary>
    /// 유닛과 단계 설정에 사용할 행동 에셋을 생성합니다.
    /// </summary>
    private Action CreateAction(string actionName, ActionType actionType)
    {
        Action action = ScriptableObject.CreateInstance<Action>();
        action.actionName = actionName;
        action.type = actionType;
        action.value = 3;
        action.cost = 1;
        disposableObjects.Add(action);
        return action;
    }

    /// <summary>
    /// 전투 이벤트 콜백과 같은 완료 흐름을 테스트에서 호출합니다.
    /// </summary>
    private void InvokePrivatePlayerActionCompleted(TutorialRuntimeController target)
    {
        System.Reflection.MethodInfo method = typeof(TutorialRuntimeController).GetMethod(
            "HandlePlayerActionCompleted",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        method.Invoke(target, null);
    }
}
