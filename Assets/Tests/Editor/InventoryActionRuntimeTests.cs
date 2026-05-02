using NUnit.Framework;
using UnityEngine;
using Game.Save;

public class InventoryActionRuntimeTests
{
    private GameObject managerObject;
    private InventoryManager inventoryManager;

    [SetUp]
    public void SetUp()
    {
        inventoryManager = InventoryManager.Instance;
        managerObject = inventoryManager.gameObject;
        inventoryManager.ClearInventory();
    }

    [TearDown]
    public void TearDown()
    {
        if (inventoryManager != null)
            inventoryManager.ClearInventory();
    }

    [Test]
    public void AddAction_ReusesExistingInventoryActionForSameActionDataId()
    {
        Action action = CreateAction("Slash", "slash");

        InventoryAction first = inventoryManager.AddAction(action);
        InventoryAction second = inventoryManager.AddAction(action);

        Assert.That(second, Is.SameAs(first));
        Assert.That(inventoryManager.InventoryActions.Count, Is.EqualTo(1));
    }

    [Test]
    public void ExportAndImportSaveData_RestoresActionByActionDataId()
    {
        Action action = CreateAction("Guard", "guard");
        InventoryAction original = inventoryManager.AddAction(action);
        original.level = 2;

        InventorySaveData saveData = inventoryManager.ExportSaveData();

        inventoryManager.ClearInventory();
        inventoryManager.InitializeFromLoad(saveData);

        Assert.That(inventoryManager.InventoryActions.Count, Is.EqualTo(1));
        InventoryAction restored = inventoryManager.InventoryActions[0];
        Assert.That(restored.instanceId, Is.EqualTo(original.instanceId));
        Assert.That(restored.actionDataId, Is.EqualTo("guard"));
        Assert.That(restored.baseAction, Is.SameAs(action));
        Assert.That(restored.modifiedValue, Is.EqualTo(20));
        Assert.That(restored.modifiedCost, Is.EqualTo(7));
    }

    [Test]
    public void DeckAction_UsesLevelBasedInventoryActionValuesWithoutMutatingBaseAction()
    {
        Action action = CreateAction("Heavy Slash", "heavy-slash");
        InventoryAction inventoryAction = inventoryManager.AddAction(action);
        inventoryAction.level = 3;

        DeckAction deckAction = new DeckAction(inventoryAction);

        Assert.That(deckAction.currentCombatValue, Is.EqualTo(30));
        Assert.That(deckAction.currentCombatCost, Is.EqualTo(12));
        Assert.That(action.value, Is.EqualTo(10));
        Assert.That(action.cost, Is.EqualTo(2));
    }

    [Test]
    public void CanApplyReward_BlocksActionRewardWhenActionAlreadyOwned()
    {
        Action action = CreateAction("Pierce", "pierce");
        inventoryManager.AddAction(action);
        RewardData reward = ScriptableObject.CreateInstance<RewardData>();
        reward.rewardType = RewardType.AddAction;
        reward.actionReward = action;

        StageRewardFlowManager flowManager = new StageRewardFlowManager(
            null,
            null,
            null,
            () => new System.Collections.Generic.List<Unit>(),
            () => { },
            () => null,
            _ => { },
            () => { });

        RewardApplicationResult result = flowManager.CanApplyReward(reward);

        Assert.That(result.CanApply, Is.False);
        Assert.That(result.failureReason, Is.EqualTo("Action is already owned."));
    }

    private static Action CreateAction(string name, string actionId)
    {
        Action action = ScriptableObject.CreateInstance<Action>();
        action.name = name;
        action.actionId = actionId;
        action.actionName = name;
        action.type = ActionType.Attack;
        action.value = 10;
        action.cost = 2;
        return action;
    }
}
