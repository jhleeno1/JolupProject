public static class ActionRuntimeFactory
{
    public static DeckAction CreateDeckAction(InventoryAction inventoryAction)
    {
        return inventoryAction != null ? new DeckAction(inventoryAction) : null;
    }
}
