using System.Collections.Generic;
using Game.Save;
using UnityEngine;

public class InventoryManager : Singleton<InventoryManager>
{
    [Header("Owned inventory actions")]
    [SerializeField] private List<InventoryAction> _inventoryActions = new List<InventoryAction>();

    public IReadOnlyList<InventoryAction> InventoryActions => _inventoryActions;

    protected override void Awake()
    {
        base.Awake();
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
    }

    public InventoryAction AddAction(Action baseAction)
    {
        if (baseAction == null)
            return null;

        string actionDataId = ActionDatabase.GetActionDataId(baseAction);
        InventoryAction existingAction = FindByActionDataId(actionDataId);
        if (existingAction != null)
        {
            if (existingAction.baseAction == null)
                existingAction.baseAction = baseAction;

            existingAction.RecalculateModifiedValues();
            Debug.Log($"[PlayerInventory] Action already owned: {actionDataId}");
            return existingAction;
        }

        InventoryAction newInstance = new InventoryAction(baseAction);
        _inventoryActions.Add(newInstance);

        Debug.Log($"[PlayerInventory] Added action: {baseAction.name} ({newInstance.instanceId})");
        return newInstance;
    }

    public void AddModifiedAction(InventoryAction modifiedAction)
    {
        if (modifiedAction == null)
            return;

        InventoryAction existingAction = FindByActionDataId(modifiedAction.actionDataId);
        if (existingAction != null)
            return;

        EnsureRuntimeFields(modifiedAction);
        modifiedAction.RecalculateModifiedValues();
        _inventoryActions.Add(modifiedAction);
    }

    public bool RemoveAction(InventoryAction actionInstance)
    {
        if (actionInstance == null)
            return false;

        return _inventoryActions.Remove(actionInstance);
    }

    public InventoryAction FindByInstanceId(string instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            return null;

        for (int i = 0; i < _inventoryActions.Count; i++)
        {
            InventoryAction inventoryAction = _inventoryActions[i];
            if (inventoryAction != null && string.Equals(inventoryAction.instanceId, instanceId, System.StringComparison.Ordinal))
                return inventoryAction;
        }

        return null;
    }

    public InventoryAction FindByActionDataId(string actionDataId)
    {
        if (string.IsNullOrWhiteSpace(actionDataId))
            return null;

        for (int i = 0; i < _inventoryActions.Count; i++)
        {
            InventoryAction inventoryAction = _inventoryActions[i];
            if (inventoryAction != null && string.Equals(inventoryAction.actionDataId, actionDataId, System.StringComparison.Ordinal))
                return inventoryAction;
        }

        return null;
    }

    public List<InventoryAction> GetAllActions()
    {
        return new List<InventoryAction>(_inventoryActions);
    }

    public void ClearInventory()
    {
        _inventoryActions.Clear();
        Debug.Log("[PlayerInventory] Inventory cleared.");
    }

    public void InitializeNewInventory()
    {
        ClearInventory();
    }

    public InventorySaveData ExportSaveData()
    {
        InventorySaveData saveData = new InventorySaveData();
        for (int i = 0; i < _inventoryActions.Count; i++)
        {
            InventoryAction inventoryAction = _inventoryActions[i];
            if (inventoryAction == null)
                continue;

            EnsureRuntimeFields(inventoryAction);
            saveData.inventoryActions.Add(new InventoryActionSaveData(inventoryAction));
        }

        return saveData;
    }

    public void InitializeFromLoad(InventorySaveData saveData, ActionDatabase actionDatabase = null)
    {
        ClearInventory();
        if (saveData == null || saveData.inventoryActions == null)
            return;

        for (int i = 0; i < saveData.inventoryActions.Count; i++)
        {
            InventoryActionSaveData actionSaveData = saveData.inventoryActions[i];
            InventoryAction inventoryAction = RestoreInventoryAction(actionSaveData, actionDatabase);
            if (inventoryAction != null && FindByActionDataId(inventoryAction.actionDataId) == null)
                _inventoryActions.Add(inventoryAction);
        }
    }

    public void InitializeFromLoad(List<InventoryAction> loadedActions)
    {
        ClearInventory();
        if (loadedActions == null)
            return;

        for (int i = 0; i < loadedActions.Count; i++)
            AddModifiedAction(loadedActions[i]);
    }

    private InventoryAction RestoreInventoryAction(InventoryActionSaveData saveData, ActionDatabase actionDatabase)
    {
        if (saveData == null || string.IsNullOrWhiteSpace(saveData.actionDataId))
            return null;

        Action baseAction = actionDatabase != null ? actionDatabase.FindAction(saveData.actionDataId) : null;
        if (baseAction == null)
            baseAction = ActionDatabase.FindLoadedAction(saveData.actionDataId);

        if (baseAction == null)
        {
            Debug.LogWarning($"[PlayerInventory] Could not restore action [{saveData.actionDataId}].");
            return null;
        }

        InventoryAction inventoryAction = new InventoryAction(baseAction, saveData.level, saveData.acquiredAtStage);
        inventoryAction.instanceId = string.IsNullOrWhiteSpace(saveData.instanceId) ? inventoryAction.instanceId : saveData.instanceId;
        inventoryAction.actionDataId = saveData.actionDataId;
        inventoryAction.upgradeIds = saveData.upgradeIds != null ? new List<string>(saveData.upgradeIds) : new List<string>();
        inventoryAction.isNew = saveData.isNew;
        inventoryAction.RecalculateModifiedValues();
        return inventoryAction;
    }

    private static void EnsureRuntimeFields(InventoryAction inventoryAction)
    {
        if (inventoryAction == null)
            return;

        if (string.IsNullOrWhiteSpace(inventoryAction.instanceId))
            inventoryAction.instanceId = System.Guid.NewGuid().ToString("N");

        if (string.IsNullOrWhiteSpace(inventoryAction.actionDataId))
            inventoryAction.actionDataId = ActionDatabase.GetActionDataId(inventoryAction.baseAction);

        inventoryAction.level = Mathf.Max(1, inventoryAction.level);
    }
}
