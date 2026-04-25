using System.Collections.Generic;
using UnityEngine;
using Game.Save;

/// <summary>
/// 진행 상황(Stage, Inventory, Map)을 중앙에서 저장하고 불러오는 매니저입니다.
/// 매니저 내부 상태를 직접 조작하지 않고, 각 시스템의 캡슐화된 상태(초기화 메서드 및 ReadOnly 프로퍼티)를 이용합니다.
/// </summary>
public class SaveManager : Singleton<SaveManager>
{
    private const string SAVE_KEY = "SaveData";
    private const string SAVE_FILE_PREFIX = "save_slot_";
    private const string SAVE_FILE_EXT = ".es3";

    private int activeSlotIndex = 0;
    private string ActiveFileName => $"{SAVE_FILE_PREFIX}{activeSlotIndex}{SAVE_FILE_EXT}";

    /// <summary>
    /// 활성 세이브 슬롯을 변경합니다.
    /// 현재는 단일 슬롯(0)만 사용하며, 향후 멀티 슬롯 확장 시 타이틀 UI에서 호출합니다.
    /// </summary>
    public void SetActiveSlot(int slotIndex)
    {
        activeSlotIndex = slotIndex;
        Debug.Log($"[SaveManager] Active save slot set to: {activeSlotIndex} ({ActiveFileName})");
    }

    public int ActiveSlotIndex => activeSlotIndex;

    protected override void Awake()
    {
        base.Awake();
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 세이브 파일이 존재하는지 확인합니다.
    /// </summary>
    public bool HasSaveFile()
    {
        return ES3.KeyExists(SAVE_KEY, ActiveFileName);
    }

    /// <summary>
    /// 현재 각 매니저의 상태를 수집하여 하나의 통합 세이브 파일을 생성합니다.
    /// </summary>
    public void SaveGame()
    {
        Debug.Log("[SaveManager] 진행 상황 저장을 시작합니다...");

        SaveData data = new SaveData();

        // 1. Stage Data (상태 접근)
        if (StageRouteManager.Instance != null)
        {
            data.StageProgressData.StageData.currentStage = StageRouteManager.Instance.currentStage;
            data.StageProgressData.StageData.generatedSeed = StageRouteManager.Instance.GeneratedSeed;
            // 현재 노드 위치 식별
            data.StageProgressData.StageData.currentStageNumber = StageRouteManager.Instance.currentStage;
                
            // 만들어진 노드들 복사
            data.StageProgressData.StageData.generatedNodes.AddRange(StageRouteManager.Instance.GeneratedStageNodes);
        }

        // 2. Inventory Data (상태 접근)
        if (InventoryManager.Instance != null)
        {
            data.StageProgressData.InventoryData.inventoryActions.AddRange(InventoryManager.Instance.InventoryActions);
        }

        // 3. Map Data
        if (MapManager.Instance != null)
        {
            // 현재 MapManager는 단순히 Stage 번호 기반 연산이지만, 
            // 확장을 고려하여 스테이지 정보를 함께 저장합니다.
            data.StageProgressData.MapData.currentMapStageIndex = data.StageProgressData.StageData.currentStage;
        }

        // 4. Story Data
        if (Global.Story.StoryManager.Instance != null)
        {
            data.StoryData.activeStoryKeys.AddRange(Global.Story.StoryManager.Instance.GetActiveKeys());
        }

        if (RunEconomyManager.Instance != null)
        {
            data.StageProgressData.EconomyData.currentGold = RunEconomyManager.Instance.CurrentGold;
        }

        if (RunShopStateRepository.Instance != null)
        {
            data.StageProgressData.ShopData.shopStates.AddRange(RunShopStateRepository.Instance.ExportStates());
        }

        // Easy Save 3 저장
        ES3.Save<SaveData>(SAVE_KEY, data, ActiveFileName);
        
        Debug.Log("[SaveManager] 게임 저장 완료!");
        
        // UI 피드백 용도
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.UpdateDebugText("진행 상황 저장 완료!");
        }
    }

    /// <summary>
    /// 세이브 파일에서 데이터를 읽어와 그대로 반환합니다.
    /// 실질적인 초기화 실행은 GameInitializer가 담당합니다.
    /// </summary>
    public SaveData LoadGameData()
    {
        if (HasSaveFile())
        {
            Debug.Log("[SaveManager] 세이브 데이터를 로드합니다...");
            return ES3.Load<SaveData>(SAVE_KEY, ActiveFileName);
        }

        Debug.LogWarning("[SaveManager] 세이브 파일이 존재하지 않습니다!");
        return null;
    }

    /// <summary>
    /// 현재 슬롯의 '스테이지 진행 상황(StageProgressData)'만 초기화하여 덮어씁니다.
    /// 스토리 데이터 등 영구 세이브 영역은 보존됩니다.
    /// 게임 오버, 허브 복귀, 재시작 시 호출됩니다.
    /// </summary>
    public void ClearStageProgress()
    {
        if (!HasSaveFile())
        {
            Debug.Log("[SaveManager] 세이브 파일이 없으므로 초기화할 진행 상황이 없습니다.");
            return;
        }

        SaveData data = ES3.Load<SaveData>(SAVE_KEY, ActiveFileName);
        data.StageProgressData = new StageProgressSaveData();

        ES3.Save<SaveData>(SAVE_KEY, data, ActiveFileName);
        Debug.Log("[SaveManager] 스테이지 진행 상황이 초기화되었습니다. (세이브 파일 보존)");
    }

    /// <summary>
    /// 디버그 전용: 세이브 파일 전체를 삭제합니다.
    /// 게임 로직에서 호출하지 마십시오. 유저의 명시적 요청(디버그 콘솔 등)에서만 사용합니다.
    /// </summary>
    public void DeleteSaveGame()
    {
        if (HasSaveFile())
        {
            ES3.DeleteKey(SAVE_KEY, ActiveFileName);
            Debug.Log("[SaveManager] 세이브 파일 삭제 완료!");
        }
    }
}
