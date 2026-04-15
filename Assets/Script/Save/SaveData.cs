using System;
using System.Collections.Generic;

namespace Game.Save
{
    /// <summary>
    /// 세이브 파일에 기록될 데이터 형식을 정의하는 Root 클래스입니다.
    /// 오직 도메인 데이터(순수 데이터) 객체 집합으로 구성됩니다.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public StorySaveData StoryData = new StorySaveData();// 스토리 세이브 정보
        public StageProgressSaveData StageProgressData = new StageProgressSaveData();// 현재 진행중인 스테이지의 진행 정보
    }

    [Serializable]
    public class StorySaveData
    {
        public List<Global.Story.StoryKey> activeStoryKeys = new List<Global.Story.StoryKey>();
    }

    /// <summary>
    /// 현재 진행 중인 스테이지(런)에 대한 진행 상황을 담는 클래스
    /// </summary>
    [Serializable]
    public class StageProgressSaveData
    {
        public StageSaveData StageData = new StageSaveData();
        public InventorySaveData InventoryData = new InventorySaveData();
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
        
        // 어떤 노드에 위치해있는지 (없으면 널 또는 빈 문자열, 혹은 식별자)
        // StageNodeRuntimeData 에 NodeId 가 있으나 이건 Definition의 아이디로 중복일 수 있으므로
        // 전체 진행 중인 StageNumber를 통해 노드를 판별합니다. (현재는 한 스테이지에 1개의 노드만 생성되는 선형 구조이므로 StageNumber만 알아도 됨)
        public int currentStageNumber = 1; 
    }

    [Serializable]
    public class InventorySaveData
    {
        // Easy Save 3는 List<InventoryAction>의 참조(내부 Action 필드)를 Reference Manager로 자동 관리합니다.
        // 따라서 원본 데이터를 담는 List를 통째로 보관합니다.
        public List<InventoryAction> inventoryActions = new List<InventoryAction>();
    }

    [Serializable]
    public class MapSaveData
    {
        // 향후 추가될 월드 상태 등 (현재는 StageNumber로 맵 인덱싱 중이나 일단 확장성을 위해 분리)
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
