using UnityEngine;

/// <summary>
/// 게임의 최상위 상태를 정의합니다.
/// GameStateManager가 이 상태에 따라 루트 오브젝트를 활성/비활성 전환합니다.
/// </summary>
public enum GameState
{
    Lobby,
    InGame
}

/// <summary>
/// 게임의 현재 상태(로비, 인게임 등)를 관리하고,
/// 상태에 따라 최상위 루트 오브젝트를 활성/비활성 전환합니다.
/// 
/// [사용법]
/// 1. 씬의 항상 활성화된 오브젝트(예: [Managers])에 이 컴포넌트를 부착합니다.
/// 2. 인스펙터에서 stateRoot_Lobby에 로비 루트 오브젝트를 할당합니다.
/// 3. (선택) stateRoot_InGame에 인게임 루트 오브젝트를 할당합니다 (미할당 시 무시).
/// 4. 게임 시작 시 자동으로 Lobby 상태로 진입합니다.
/// </summary>
public class GameStateManager : Singleton<GameStateManager>
{
    [Header("State Root Objects")]
    [Tooltip("로비 상태일 때 활성화할 루트 오브젝트")]
    [SerializeField] private GameObject stateRoot_Lobby;

    [Tooltip("인게임 상태일 때 활성화할 루트 오브젝트 (미할당 시 무시)")]
    [SerializeField] private GameObject stateRoot_InGame;

    public GameState CurrentState { get; private set; }

    /// <summary>
    /// 상태가 전환될 때 발생합니다. (oldState, newState)
    /// </summary>
    public event System.Action<GameState, GameState> OnStateChanged;

    private void Start()
    {
        ChangeState(GameState.Lobby);
    }

    /// <summary>
    /// 게임 상태를 전환합니다. 해당 상태의 루트 오브젝트만 활성화됩니다.
    /// </summary>
    public void ChangeState(GameState newState)
    {
        GameState oldState = CurrentState;
        CurrentState = newState;

        // 모든 상태 루트 비활성화
        if (stateRoot_Lobby != null) stateRoot_Lobby.SetActive(false);
        if (stateRoot_InGame != null) stateRoot_InGame.SetActive(false);

        // 현재 상태에 해당하는 루트만 활성화
        switch (newState)
        {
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
}
