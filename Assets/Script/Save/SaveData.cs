using System;
using System.Collections.Generic;

namespace Game.Save
{
    [Serializable]
    public class SaveData
    {
        public StorySaveData StoryData = new StorySaveData();
        public StageProgressSaveData StageProgressData = new StageProgressSaveData();
    }

    [Serializable]
    public class StorySaveData
    {
        public List<Global.Story.StoryKey> activeStoryKeys = new List<Global.Story.StoryKey>();
    }

    [Serializable]
    public class StageProgressSaveData
    {
        public StageSaveData StageData = new StageSaveData();
        public InventorySaveData InventoryData = new InventorySaveData();
        public PlayerDeckSaveData DeckData = new PlayerDeckSaveData();
        public MapSaveData MapData = new MapSaveData();
        public EconomySaveData EconomyData = new EconomySaveData();
        public ShopSaveData ShopData = new ShopSaveData();
    }

    [Serializable]
    public class StageSaveData
    {
        public int currentStage = 1;
        public int generatedSeed;
        public List<StageNodeRuntimeData> generatedNodes = new List<StageNodeRuntimeData>();
        public int currentStageNumber = 1;
    }

    [Serializable]
    public class InventorySaveData
    {
        public List<InventoryActionSaveData> inventoryActions = new List<InventoryActionSaveData>();
    }

    [Serializable]
    public class InventoryActionSaveData
    {
        public string instanceId;
        public string actionDataId;
        public int level = 1;
        public List<string> upgradeIds = new List<string>();
        public int acquiredAtStage;
        public bool isNew;

        public InventoryActionSaveData()
        {
        }

        public InventoryActionSaveData(InventoryAction inventoryAction)
        {
            if (inventoryAction == null)
                return;

            instanceId = inventoryAction.instanceId;
            actionDataId = inventoryAction.actionDataId;
            level = inventoryAction.level;
            upgradeIds = inventoryAction.upgradeIds != null ? new List<string>(inventoryAction.upgradeIds) : new List<string>();
            acquiredAtStage = inventoryAction.acquiredAtStage;
            isNew = inventoryAction.isNew;
        }
    }

    [Serializable]
    public class PlayerDeckSaveData
    {
        public List<EquippedActionSlotSaveData> equippedSlots = new List<EquippedActionSlotSaveData>();
    }

    [Serializable]
    public class EquippedActionSlotSaveData
    {
        public int deckSlotIndex;
        public string equippedInventoryActionInstanceId;
    }

    [Serializable]
    public class MapSaveData
    {
        public int currentMapStageIndex;
    }

    [Serializable]
    public class EconomySaveData
    {
        public int currentGold;
    }

    [Serializable]
    public class ShopSaveData
    {
        public List<ShopNodeState> shopStates = new List<ShopNodeState>();
    }
}
