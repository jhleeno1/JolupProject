using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// F2 키를 눌러 띄울 수 있는 개발자용 디버그 콘솔 창입니다.
/// </summary>
public class DebugConsole : MonoBehaviour
{
    private bool showDebugWindow = false;
    private Rect windowRect = new Rect(20, 20, 600, 450); // 창 크기를 넓혔습니다.

    [Header("테스트용 유물")]
    public Relic testRelic;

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
            if (TestLogic.Instance != null && TestLogic.Instance.field.allies.Count > 0)
            {
                Unit player = TestLogic.Instance.field.allies[0];
                if (player.statusEffects != null)
                {
                    player.statusEffects.AddEffect(new StatusEffect_Example(10));
                    TestLogic.Instance.UpdateDebugText($"[{player.unitName}]에게 독 10 부여 완료");
                }
            }
        }

        // 창을 드래그해서 움직일 수 있도록 해줌
        GUI.DragWindow(new Rect(0, 0, 10000, 10000));
    }

}