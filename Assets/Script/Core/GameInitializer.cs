using UnityEngine;
using Game.Save;

/// <summary>
/// 게임 시작 시점의 진입점(Entry Point)입니다.
/// 매니저들이 임의의 시점에 Start() 되던 것을 통제하며,
/// 세이브 데이터 유무(또는 로비 선택 플래그)에 따라 초기화 순서와 매개변수를 제어합니다.
/// </summary>
public class GameInitializer : MonoBehaviour
{
    [Header("초기화 설정")]
    [Tooltip("진행 상황 저장 데이터를 기반으로 시작할지 여부를 결정하는 전역 플래그입니다.")]
    public static bool ShouldLoadFromSave = false;

    [Header("플레이어 유닛")]
    [Tooltip("게임 시작 시 소환할 아군 유닛 데이터")]
    [SerializeField] private UnitData allyUnitData;
    [SerializeField] private ActionDatabase actionDatabase;

    /// <summary>
    /// 전투 UI 레이아웃 상태 전환을 초기화할 컨트롤러입니다.
    /// </summary>
    [SerializeField] private BattleUILayoutStateController battleUILayoutStateController;

    /// <summary>
    /// 비주얼 재생 중 예정 행동 UI 표시를 초기화할 컨트롤러입니다.
    /// </summary>
    [SerializeField] private BattlePlannedActionVisualController battlePlannedActionVisualController;

    [SerializeField] private BattleUIManager battleUIManager;

    // Start()에서의 자동 실행을 제거하였습니다.
    // 이제 InitializeGame()은 로비(LobbyUIController)에서 맵 선택 시 명시적으로 호출됩니다.

    public void InitializeGame(bool loadFromSave)
    {
        Debug.Log("[GameInitializer] 시스템 의존성 초기화를 시작합니다...");

        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.Initialize();
        }

        if (battleUILayoutStateController != null)
        {
            battleUILayoutStateController.Initialize();
        }

        BattleUIManager resolvedBattleUIManager = battleUIManager != null ? battleUIManager : BattleUIManager.Instance;
        if (resolvedBattleUIManager != null)
        {
            resolvedBattleUIManager.Initialize();
        }

        if (battlePlannedActionVisualController != null)
        {
            battlePlannedActionVisualController.Initialize();
        }

        // 0. 전투/플레이어 기본 세팅 (새 게임이든 로드든 플레이어 캐릭터는 씬에 존재해야 함)
        if (!loadFromSave && BattleManager.Instance != null)
        {
            BattleManager.Instance.ClearBattleField(clearAllies: true);
        }

        if (BattleManager.Instance != null && allyUnitData != null)
        {
            BattleManager.Instance.SpawnAlly(allyUnitData);
        }

        bool hasSave = loadFromSave && SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();

        if (hasSave)
        {
            SaveData save = SaveManager.Instance.LoadGameData();
            if (save != null)
            {
                // [이어하기 프로세스]
                Debug.Log("[GameInitializer] == 세이브 데이터 기반으로 시스템을 복구합니다 ==");
                
                // 1. 인벤토리 상태 복구
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.InitializeFromLoad(save.StageProgressData.InventoryData, actionDatabase);
                }

                if (RunEconomyManager.Instance != null)
                {
                    RunEconomyManager.Instance.ResetRun();
                    int savedGold = save.StageProgressData.EconomyData != null ? save.StageProgressData.EconomyData.currentGold : 0;
                    RunEconomyManager.Instance.InitializeFromLoad(savedGold);
                }

                if (RunShopStateRepository.Instance != null)
                {
                    RunShopStateRepository.Instance.ResetRun();
                    RunShopStateRepository.Instance.ImportStates(save.StageProgressData.ShopData != null ? save.StageProgressData.ShopData.shopStates : null);
                }

                // 2. 스테이지/루트 상태 복구 (맵 생성 및 첫 노드 진입 트리거)
                if (StageManager.Instance != null)
                {
                    StageManager.Instance.RestoreRouteFromSaveData(save.StageProgressData.StageData.routeData);
                }
                // 3. 스토리 상태 복구
                if (Global.Story.StoryManager.Instance != null)
                {
                    Global.Story.StoryManager.Instance.InitializeFromLoad(save.StoryData.activeStoryKeys);
                }
            }
        }
        else
        {
            // [새 게임 프로세스]
            Debug.Log("[GameInitializer] == 새 게임을 시작합니다 ==");

            if (SaveManager.Instance != null)
            {
                 // 새 게임 시작 시 이전 세이브가 남아있으면 삭제할 수 있습니다. 
                 // SaveManager.Instance.DeleteSaveGame();
            }

            // 1. 인벤토리 초기화 (빈 상태)
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.InitializeNewInventory();
            }

            if (RunEconomyManager.Instance != null)
            {
                RunEconomyManager.Instance.ResetRun();
            }

            if (RunShopStateRepository.Instance != null)
            {
                RunShopStateRepository.Instance.ResetRun();
            }

            // 2. 루트 초기화 (트리 빌드, 첫 노드 진입 진행)
            if (StageManager.Instance != null)
            {
                StageManager.Instance.InitializeNewRun();
            }
            // 3. 스토리 초기화 (빈 상태)
            if (Global.Story.StoryManager.Instance != null)
            {
                Global.Story.StoryManager.Instance.InitializeNewRun();
            }
        }
    }

}
