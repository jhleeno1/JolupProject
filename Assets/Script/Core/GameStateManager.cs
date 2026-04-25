using UnityEngine;

/// <summary>
/// 게임의 최상위 상태를 정의합니다.
/// GameStateManager가 이 상태에 따라 루트 오브젝트를 활성/비활성 전환합니다.
/// </summary>
public enum GameState
{
    Title,
    Lobby,
    InGame
}

/// <summary>
/// 게임의 현재 상태(타이틀, 로비, 인게임 등)를 관리하고,
/// 상태에 따라 최상위 루트 오브젝트를 활성/비활성 전환합니다.
/// 
/// [사용법]
/// 1. 씬의 항상 활성화된 오브젝트(예: [Managers])에 이 컴포넌트를 부착합니다.
/// 2. 인스펙터에서 각 상태의 루트 오브젝트를 할당합니다.
/// 3. 게임 시작 시 자동으로 Title 상태로 진입합니다.
/// </summary>
public class GameStateManager : Singleton<GameStateManager>
{
    [Header("State Root Objects")]
    [Tooltip("타이틀 상태일 때 활성화할 루트 오브젝트")]
    [SerializeField] private GameObject stateRoot_Title;

    [Tooltip("로비 상태일 때 활성화할 루트 오브젝트")]
    [SerializeField] private GameObject stateRoot_Lobby;

    [Tooltip("인게임 상태일 때 활성화할 루트 오브젝트 (미할당 시 무시)")]
    [SerializeField] private GameObject stateRoot_InGame;

    public GameState CurrentState { get; private set; }

    /// <summary>
    /// 현재 활성 세이브 슬롯 인덱스입니다.
    /// 현재는 단일 슬롯(0)만 사용하며, 향후 멀티 슬롯 확장 시 타이틀 UI에서 설정합니다.
    /// </summary>
    public int ActiveSlotIndex { get; set; } = 0;

    /// <summary>
    /// 상태가 전환될 때 발생합니다. (oldState, newState)
    /// </summary>
    public event System.Action<GameState, GameState> OnStateChanged;

    private void Start()
    {
        ChangeState(GameState.Title);
    }

    /// <summary>
    /// 게임 상태를 전환합니다. 해당 상태의 루트 오브젝트만 활성화됩니다.
    /// </summary>
    public void ChangeState(GameState newState)
    {
        GameState oldState = CurrentState;
        CurrentState = newState;

        // 모든 상태 루트 비활성화
        if (stateRoot_Title != null) stateRoot_Title.SetActive(false);
        if (stateRoot_Lobby != null) stateRoot_Lobby.SetActive(false);
        if (stateRoot_InGame != null) stateRoot_InGame.SetActive(false);

        // 현재 상태에 해당하는 루트만 활성화
        switch (newState)
        {
            case GameState.Title:
                if (stateRoot_Title != null) stateRoot_Title.SetActive(true);
                break;
            case GameState.Lobby:
                if (stateRoot_Lobby != null) stateRoot_Lobby.SetActive(true);
                break;
            case GameState.InGame:
                if (stateRoot_InGame != null) stateRoot_InGame.SetActive(true);
                break;
        }

        OnStateChanged?.Invoke(oldState, newState);
        Debug.Log($"[GameStateManager] State changed: {oldState} → {newState}");
    }

    /// <summary>
    /// 인게임에서 로비로 복귀합니다.
    /// 모든 런 상태(전투, 스테이지, 경제, 인벤토리, UI)를 정리한 뒤 Lobby 상태로 전환합니다.
    /// </summary>
    public void ReturnToLobby()
    {
        Debug.Log("[GameStateManager] == 로비로 복귀합니다 ==");

        // 1. 전투 정리 (유닛 파괴, 코루틴 중단)
        if (BattleManager.Instance != null)
            BattleManager.Instance.ClearBattleField(clearAllies: true);

        // 2. 스테이지/루트 코루틴 중단
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.StopAllCoroutines();
        if (StageManager.Instance != null)
            StageManager.Instance.StopAllCoroutines();

        // 3. 경제/상점/인벤토리 초기화
        if (RunEconomyManager.Instance != null)
            RunEconomyManager.Instance.ResetRun();
        if (RunShopStateRepository.Instance != null)
            RunShopStateRepository.Instance.ResetRun();
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.ClearInventory();

        // 4. UI 정리
        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.ClearDeckUI();

        // 5. 세이브 스테이지 진행 상황 초기화 (파일 삭제 아님)
        if (SaveManager.Instance != null)
            SaveManager.Instance.ClearStageProgress();

        // 6. 로비 상태로 전환
        ChangeState(GameState.Lobby);

        Debug.Log("[GameStateManager] 로비 복귀 완료.");
    }

    /// <summary>
    /// 현재 런을 재시작합니다.
    /// 모든 상태를 정리한 뒤 같은 StageRunConfiguration으로 게임을 다시 시작합니다.
    /// </summary>
    public void RestartCurrentRun()
    {
        Debug.Log("[GameStateManager] == 현재 런 재시작 ==");

        // 재시작 시 같은 런 설정을 재사용하기 위해 미리 저장
        StageRunConfiguration currentConfig = StageRouteManager.Instance != null
            ? StageRouteManager.Instance.CurrentRunConfiguration
            : null;

        // 1. 전투 정리
        if (BattleManager.Instance != null)
            BattleManager.Instance.ClearBattleField(clearAllies: true);

        // 2. 스테이지/루트 코루틴 중단
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.StopAllCoroutines();
        if (StageManager.Instance != null)
            StageManager.Instance.StopAllCoroutines();

        // 3. 경제/상점/인벤토리 초기화
        if (RunEconomyManager.Instance != null)
            RunEconomyManager.Instance.ResetRun();
        if (RunShopStateRepository.Instance != null)
            RunShopStateRepository.Instance.ResetRun();
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.ClearInventory();

        // 4. UI 정리
        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.ClearDeckUI();

        // 5. 세이브 스테이지 진행 상황 초기화
        if (SaveManager.Instance != null)
            SaveManager.Instance.ClearStageProgress();

        // 6. 같은 런 설정 재적용
        if (StageRouteManager.Instance != null && currentConfig != null)
            StageRouteManager.Instance.SetRunConfiguration(currentConfig);

        // 7. InGame 상태로 전환 + 게임 재초기화
        ChangeState(GameState.InGame);

        GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
        if (initializer != null)
            initializer.InitializeGame(loadFromSave: false);
        else
            Debug.LogWarning("[GameStateManager] GameInitializer를 찾을 수 없습니다!");

        Debug.Log("[GameStateManager] 런 재시작 완료.");
    }
}
