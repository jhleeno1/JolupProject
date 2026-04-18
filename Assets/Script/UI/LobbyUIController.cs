using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 임시 로비 화면 컨트롤러입니다.
/// 두 개의 맵 버튼(챕터 1, 튜토리얼)을 통해 인게임에 진입합니다.
/// 
/// [씬 구성 방법]
/// 1. 로비용 Canvas를 만들고, 이 스크립트를 부착합니다.
/// 2. Canvas 안에 버튼 2개를 만들고 인스펙터에 할당합니다.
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

    private void OnEnable()
    {
        if (button_Chapter1 != null)
            button_Chapter1.onClick.AddListener(OnChapter1Selected);
        if (button_Tutorial != null)
            button_Tutorial.onClick.AddListener(OnTutorialSelected);
    }

    private void OnDisable()
    {
        if (button_Chapter1 != null)
            button_Chapter1.onClick.RemoveListener(OnChapter1Selected);
        if (button_Tutorial != null)
            button_Tutorial.onClick.RemoveListener(OnTutorialSelected);
    }

    private void OnChapter1Selected()
    {
        StartMap(mapConfig_Chapter1);
    }

    private void OnTutorialSelected()
    {
        StartMap(mapConfig_Tutorial);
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

        // 3. 게임 초기화 시작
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
