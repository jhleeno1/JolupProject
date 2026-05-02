using UnityEngine;

public class Unit_Player : Unit
{
    private void Awake()
    {
        unitType = UnitType.Ally;
    }

    protected override void HandleTurnStarted(Unit unit)
    {
        base.HandleTurnStarted(unit);
    }

    protected override void HandleTargetSelected(Unit target)
    {
        base.HandleTargetSelected(target);
    }

    public override void Init(UnitData data)
    {
        base.Init(data);

        if (InventoryManager.Instance == null)
            return;

        if (InventoryManager.Instance.InventoryActions.Count == 0)
            AddInitialDeckToInventory();

        BuildDeckFromInventory();
    }

    private void AddInitialDeckToInventory()
    {
        for (int i = 0; i < attackActions.Count; i++)
            InventoryManager.Instance.AddAction(attackActions[i].baseAction);

        for (int i = 0; i < defenseActions.Count; i++)
            InventoryManager.Instance.AddAction(defenseActions[i].baseAction);
    }

    private void BuildDeckFromInventory()
    {
        attackActions.Clear();
        defenseActions.Clear();

        foreach (InventoryAction inventoryAction in InventoryManager.Instance.InventoryActions)
        {
            DeckAction deckAction = ActionRuntimeFactory.CreateDeckAction(inventoryAction);
            if (deckAction == null)
                continue;

            if (deckAction.Type == ActionType.Attack)
                attackActions.Add(deckAction);
            else
                defenseActions.Add(deckAction);
        }

        Debug.Log($"[{unitName}] Deck built from inventory. Attack: {attackActions.Count}, Defense: {defenseActions.Count}");
    }
}
