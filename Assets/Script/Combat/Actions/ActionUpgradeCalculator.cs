public static class ActionUpgradeCalculator
{
    public static int CalculateValue(Action baseAction, InventoryAction inventoryAction)
    {
        if (baseAction == null)
            return 0;

        return baseAction.value + GetValueBonus(inventoryAction);
    }

    public static int CalculateCost(Action baseAction, InventoryAction inventoryAction)
    {
        if (baseAction == null)
            return 0;

        return baseAction.cost + GetCostBonus(inventoryAction);
    }

    private static int GetValueBonus(InventoryAction inventoryAction)
    {
        int level = inventoryAction != null ? inventoryAction.level : 1;
        return System.Math.Max(0, level - 1) * 10;
    }

    private static int GetCostBonus(InventoryAction inventoryAction)
    {
        int level = inventoryAction != null ? inventoryAction.level : 1;
        return System.Math.Max(0, level - 1) * 5;
    }
}
