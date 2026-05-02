using System;

[Serializable]
public class DeckAction
{
    public Action baseAction;
    public InventoryAction parentInventoryAction;
    public string parentInventoryActionInstanceId;

    public int currentCombatValue;
    public int currentCombatCost;

    public ActionType Type => baseAction.type;
    public bool isExhausted = false;

    public DeckAction(Action action)
    {
        baseAction = action;
        parentInventoryAction = null;
        parentInventoryActionInstanceId = string.Empty;
        currentCombatValue = action.value;
        currentCombatCost = action.cost;
    }

    public DeckAction(InventoryAction inventoryAction)
    {
        baseAction = inventoryAction.baseAction;
        parentInventoryAction = inventoryAction;
        parentInventoryActionInstanceId = inventoryAction.instanceId;
        currentCombatValue = ActionUpgradeCalculator.CalculateValue(inventoryAction.baseAction, inventoryAction);
        currentCombatCost = ActionUpgradeCalculator.CalculateCost(inventoryAction.baseAction, inventoryAction);
    }

    public void AddCombatModifier(int valueChange, int costChange)
    {
        currentCombatValue += valueChange;
        currentCombatCost += costChange;
    }
}
