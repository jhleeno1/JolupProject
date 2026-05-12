using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryAction
{
    public string instanceId;
    public string actionDataId;
    public Action baseAction;
    public int level = 1;
    public List<string> upgradeIds = new List<string>();
    public int acquiredAtStage;
    public bool isNew = true;

    public int modifiedValue;
    public int modifiedCost;

    public InventoryAction(Action action)
        : this(action, 1, 0)
    {
    }

    public InventoryAction(Action action, int level, int acquiredAtStage)
    {
        baseAction = action;
        instanceId = Guid.NewGuid().ToString("N");
        actionDataId = ActionDatabase.GetActionDataId(action);
        this.level = Mathf.Max(1, level);
        this.acquiredAtStage = acquiredAtStage;
        isNew = true;
        RecalculateModifiedValues();
    }

    public void AddModifier(int valueChange, int costChange)
    {
        modifiedValue += valueChange;
        modifiedCost += costChange;

        string actionName = baseAction != null ? baseAction.name : actionDataId;
        Debug.Log($"[{actionName}] inventory action modified. Value {valueChange}, Cost {costChange} (current: Value {modifiedValue}, Cost {modifiedCost})");
    }

    public void RecalculateModifiedValues()
    {
        modifiedValue = ActionUpgradeCalculator.CalculateValue(baseAction, this);
        modifiedCost = ActionUpgradeCalculator.CalculateCost(baseAction, this);
    }
}
