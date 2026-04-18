using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 화면 컨트롤러입니다.
/// 맵 선택(새 게임) 및 이어하기 기능을 제공합니다.
///
/// [씬 구성 방법]
/// 1. 로비용 Canvas를 만들고, 이 스크립트를 부착합니다.
/// 2. Canvas 안에 버튼 3개를 만들고 인스펙터에 할당합니다.
/// 3. 각 맵에 해당하는 StageRunConfiguration 에셋을 인스펙터에 할당합니다.
/// 4. GameStateManager의 stateRoot_Lobby에 이 Canvas(또는 부모 오브젝트)를 할당합니다.
/// </summary>
public class LobbyUIController : MonoBehaviour
{
    [Header("Map Configurations")]
    [Tooltip("챕터 1 (기존 맵)에 해당하는 StageRunConfiguration")]
    [SerializeField] private StageRunConfiguration mapConfig_Chapter1;

    [Tooltip("튜토리얼 맵에 해당하는 StageRunConfiguration")]
    [SerializeField] private StageRunConfiguration mapConfig_Tutorial;

    [Header("UI Elements")]
    [SerializeField] private Button button_Chapter1;
    [SerializeField] private Button button_Tutorial;
    [SerializeField] private Button button_Continue;

    private void OnEnable()
    {
        if (button_Chapter1 != null)
            button_Chapter1.onClick.AddListener(OnChapter1Selected);
        if (button_Tutorial != null)
            button_Tutorial.onClick.AddListener(OnTutorialSelected);
        if (button_Continue != null)
            button_Continue.onClick.AddListener(OnContinueSelected);

        // 세이브 존재 여부에 따라 이어하기 버튼 활성/비활성
        RefreshContinueButton();
    }

    private void OnDisable()
    {
        if (button_Chapter1 != null)
            button_Chapter1.onClick.RemoveListener(OnChapter1Selected);
        if (button_Tutorial != null)
            button_Tutorial.onClick.RemoveListener(OnTutorialSelected);
        if (button_Continue != null)
            button_Continue.onClick.RemoveListener(OnContinueSelected);
    }

    /// <summary>
    /// 이어하기 버튼의 활성화 상태를 세이브 존재 여부에 따라 갱신합니다.
    /// </summary>
    private void RefreshContinueButton()
    {
        if (button_Continue == null) return;

        bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
        button_Continue.interactable = hasSave;

        Debug.Log($"[LobbyUIController] 이어하기 버튼: {(hasSave ? "활성화 (세이브 존재)" : "비활성화 (세이브 없음)")}");
    }

    private void OnChapter1Selected()
    {
        StartMap(mapConfig_Chapter1);
    }

    private void OnTutorialSelected()
    {
        StartMap(mapConfig_Tutorial);
    }

    private void OnContinueSelected()
    {
        Debug.Log("[LobbyUIController] 이어하기 선택 — 세이브 데이터에서 로드합니다.");

        // 인게임 상태로 전환
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.ChangeState(GameState.InGame);
        }

        // 세이브에서 이어하기
        GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
        if (initializer != null)
        {
            initializer.InitializeGame(loadFromSave: true);
        }
        else
        {
            Debug.LogWarning("[LobbyUIController] GameInitializer를 찾을 수 없습니다!");
        }
    }

    private void StartMap(StageRunConfiguration config)
    {
        // 1. 선택한 맵 구성을 StageRouteManager에 적용
        if (config != null && StageRouteManager.Instance != null)
        {
            StageRouteManager.Instance.SetRunConfiguration(config);
        }

        // 2. 인게임 상태로 전환 (로비 UI 비활성화)
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.ChangeState(GameState.InGame);
        }

        // 3. 게임 초기화 시작 (새 게임)
        GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
        if (initializer != null)
        {
            initializer.InitializeGame(loadFromSave: false);
        }
        else
        {
            Debug.LogWarning("[LobbyUIController] GameInitializer를 찾을 수 없습니다!");
        }
    }
}
