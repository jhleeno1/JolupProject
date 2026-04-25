using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// F2 키를 눌러 띄울 수 있는 개발자용 디버그 콘솔 창입니다.
/// </summary>
public class DebugConsole : MonoBehaviour
{
    private bool showDebugWindow = false;
    private Rect windowRect = new Rect(20, 20, 600, 450); // 창 크기를 넓혔습니다.

    [Header("테스트용 유물")]
    public Relic testRelic;
    
    [Header("테스트용 행동 에셋 추가")]
    public Action debugAddAction;

    void Update()
    {
        // F2 키를 누르면 디버깅 창 토글
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
        {
            showDebugWindow = !showDebugWindow;
        }
    }

    void OnGUI()
    {
        if (!showDebugWindow) return;

        // UI 글씨 크기 키우기
        GUI.skin.window.fontSize = 18;
        GUI.skin.button.fontSize = 16;
        GUI.skin.label.fontSize = 16;

        // 디버그 윈도우 생성
        windowRect = GUILayout.Window(0, windowRect, DebugWindow, "디버깅 콘솔 (F2로 닫기)");
    }

    void DebugWindow(int windowID)
    {
        GUILayout.Space(10);
        
        if (GUILayout.Button("플레이어(Ally) 독 10 부여 (테스트)", GUILayout.Height(40)))
        {
            if (BattleManager.Instance != null && BattleManager.Instance.field.allies.Count > 0)
            {
                Unit player = BattleManager.Instance.field.allies[0];
                if (player.statusEffects != null)
                {
                    player.statusEffects.AddEffect(new StatusEffect_Example(10));
                    BattleManager.Instance.UpdateDebugText($"[{player.unitName}]에게 독 10 부여 완료");
                }
            }
        }

        if (GUILayout.Button("디버그 행동 인벤토리 & 덱에 추가", GUILayout.Height(40)))
        {
            if (debugAddAction != null && InventoryManager.Instance != null && BattleManager.Instance != null && BattleManager.Instance.field.allies.Count > 0)
            {
                // 1. 인벤토리 마스터 덱에 저장
                InventoryAction invAction = InventoryManager.Instance.AddAction(debugAddAction);
                
                // 2. 현재 배틀 진행 중인 덱(Unit 상태)에도 즉시 변환하여 장착(동기화)
                Unit player = BattleManager.Instance.field.allies[0];
                DeckAction newDeckAction = new DeckAction(invAction);
                
                if (newDeckAction.Type == ActionType.Attack)
                    player.attackActions.Add(newDeckAction);
                else
                    player.defenseActions.Add(newDeckAction);
                    
                BattleManager.Instance.UpdateDebugText($"[{player.unitName}] 디버그용 행동 [{debugAddAction.name}] 인벤토리 및 덱 추가 완료!");
            }
            else
            {
                Debug.LogWarning("디버그를 실행하려면 인스펙터의 debugAddAction에 Action 에셋을 할당해야 합니다!");
            }
        }

        GUILayout.Space(10);
        
        // --- Story / Conversation Debug ---
        if (GUILayout.Button("스토리 이벤트 직행 테스트 (키 추가)", GUILayout.Height(40)))
        {
            if (Global.Story.StoryManager.Instance != null)
            {
                // 에디터에서 'Debug_Test_Key'를 Required로 가지는 이벤트를 만들면 됩니다.
                Global.Story.StoryManager.Instance.AddStoryKey(new Global.Story.StoryKey("Debug_Test_Key"));
                Debug.Log("[DebugConsole] 'Debug_Test_Key' 획득! 의존성이 맵핑된 스토리 이벤트가 발동합니다.");
            }
            else
            {
                Debug.LogWarning("[DebugConsole] StoryManager.Instance가 현재 씬에 존재하지 않습니다.");
            }
        }
        
        if (GUILayout.Button("대화(Conversation) 테스트 (Talk_TEST_01)", GUILayout.Height(40)))
        {
            if (Global.Story.ConversationManager.Instance != null)
            {
                // ConversationManager.cs 주석에 작성된 예제 파일 양식(Talk_TEST_01)을 테스트합니다.
                Global.Story.ConversationManager.Instance.StartConversation("Talk_Tutorial_01", () =>
                {
                    Debug.Log("<color=green>[DebugConsole]</color> 대화 테스트가 정상적으로 완료되었습니다!");
                });
            }
            else
            {
                Debug.LogWarning("[DebugConsole] 현재 씬에 ConversationManager가 존재하지 않습니다.");
            }
        }
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("현재 진행상황 저장 (ES3)", GUILayout.Height(40)))
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame();
            }
        }

        if (GUILayout.Button("저장된 게임 불러오기 (기존 데이터 로드)", GUILayout.Height(40)))
        {
            if (SaveManager.Instance != null && SaveManager.Instance.HasSaveFile())
            {
                Debug.Log("[DebugConsole] 로드 시퀀스를 위해 현재 씬을 재시작합니다.");
                
                // 씬 정보 다시 로드 -> 시작 시 GameInitializer 가 알아서 세이브를 감지하고 복구합니다!
                GameInitializer.ShouldLoadFromSave = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else
            {
                Debug.LogWarning("[DebugConsole] 세이브 파일이 없어 로드할 수 없습니다.");
            }
        }
        
        if (GUILayout.Button("세이브 파일 삭제", GUILayout.Height(30)))
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.DeleteSaveGame();
            }
        }

        GUILayout.Space(10);

        // --- 상태 전환 디버그 ---
        if (GUILayout.Button("로비로 복귀 (전투 정리 + 상태 전환)", GUILayout.Height(40)))
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.ReturnToLobby();
            }
        }

        // 창을 드래그해서 움직일 수 있도록 해줌
        GUI.DragWindow(new Rect(0, 0, 10000, 10000));
    }

}
