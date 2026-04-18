using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀(메인) 화면 컨트롤러입니다.
/// "게임 시작" 버튼을 눌러 로비로 진입합니다.
///
/// [씬 구성 방법]
/// 1. 타이틀용 Canvas를 만들고, 이 스크립트를 부착합니다.
/// 2. "게임 시작" 버튼을 만들고 인스펙터에 할당합니다.
/// 3. GameStateManager의 stateRoot_Title에 이 Canvas(또는 부모 오브젝트)를 할당합니다.
/// </summary>
public class TitleUIController : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Button button_StartGame;

    private void OnEnable()
    {
        if (button_StartGame != null)
            button_StartGame.onClick.AddListener(OnStartGameClicked);
    }

    private void OnDisable()
    {
        if (button_StartGame != null)
            button_StartGame.onClick.RemoveListener(OnStartGameClicked);
    }

    private void OnStartGameClicked()
    {
        // 단일 슬롯(0번) 활성화 — 향후 멀티 슬롯 시 여기서 슬롯 선택 UI를 거침
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SetActiveSlot(0);
        }

        // 로비로 진입
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.ActiveSlotIndex = 0;
            GameStateManager.Instance.ChangeState(GameState.Lobby);
        }

        Debug.Log("[TitleUIController] 타이틀 → 로비 전환");
    }
}
