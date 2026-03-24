using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// F2 키를 눌러 띄울 수 있는 개발자용 디버그 콘솔 창입니다.
/// </summary>
public class DebugConsole : MonoBehaviour
{
    private bool showDebugWindow = false;
    private Rect windowRect = new Rect(20, 20, 600, 450); // 창 크기를 넓혔습니다.
    private bool isEventLinked = false;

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

        // 1번 버튼: 맵 세팅 및 매니저들 연결 후 첫 노드 시작
        if (GUILayout.Button("1. 선형 맵 세팅 및 이벤트 자동 연결 (시작)", GUILayout.Height(50)))
        {
            if (MapManager.Instance != null)
            {
                MapManager.Instance.GenerateLinearMap(10); // 10개짜리 노드 맵 생성
                
                // 매니저들의 이벤트 구독 (디버그 콘솔이 브릿지 역할)
                LinkManagerEvents();

                // 0번(첫 번째) 노드로 강제 진입하여 루프 시작
                MapManager.Instance.EnterNode(0);
            }
            else
            {
                Debug.LogWarning("[DebugConsole] MapManager 인스턴스를 찾을 수 없습니다.");
            }
        }

        // 생성된 맵의 노드들 버튼으로 표시
        if (MapManager.Instance != null && MapManager.Instance.mapNodes.Count > 0)
        {
            GUILayout.Space(15);
            GUILayout.Label("스테이지 강제 이동 (클릭 시 해당 노드로 진입):");
            
            int itemsPerRow = 5;
            for (int i = 0; i < MapManager.Instance.mapNodes.Count; i += itemsPerRow)
            {
                GUILayout.BeginHorizontal();
                for (int j = 0; j < itemsPerRow; j++)
                {
                    int index = i + j;
                    if (index < MapManager.Instance.mapNodes.Count)
                    {
                        MapNode node = MapManager.Instance.mapNodes[index];
                        if (GUILayout.Button($"S {index + 1}\n({node.nodeType})", GUILayout.Height(45)))
                        {
                            MapManager.Instance.EnterNode(index);
                        }
                    }
                }
                GUILayout.EndHorizontal();
            }
        }

        GUILayout.Space(15);

        // 2번 버튼: 지정한 유물 획득
        if (GUILayout.Button("2. 테스트 유물 획득", GUILayout.Height(50)))
        {
            if (RelicManager.Instance != null && testRelic != null)
            {
                RelicManager.Instance.AddRelic(testRelic);
            }
            else
            {
                Debug.LogWarning("[DebugConsole] RelicManager 인스턴스가 없거나 testRelic이 할당되지 않았습니다.");
            }
        }

        // 창의 빈 공간을 드래그하여 이동할 수 있게 합니다.
        GUI.DragWindow(new Rect(0, 0, 10000, 10000));
    }

    /// <summary>
    /// 각 매니저 간의 결합도를 낮추기 위해 디버그용 스크립트에서 이벤트를 대신 엮어줍니다.
    /// </summary>
    private void LinkManagerEvents()
    {
        if (isEventLinked) return;

        // 1. 유닛 사망 시 (전투 상황 판별) -> 승리/패배면 StageManager에게 알림
        if (TestLogic.Instance != null && StageManager.Instance != null)
        {
            TestLogic.Instance.OnUnitDied += (deadUnit) => {
                bool hasAlly = TestLogic.Instance.field.allies.Exists(u => !u.isDead);
                bool hasEnemy = TestLogic.Instance.field.enemies.Exists(u => !u.isDead);

                if (hasAlly && !hasEnemy) StageManager.Instance.StageClear(); // 전투 클리어
                else if (!hasAlly) StageManager.Instance.GameOver();          // 게임 오버
            };
        }

        // 2. 스테이지 처리가 끝났을 때 -> MapManager에게 다음으로 넘어가라고 알림
        if (StageManager.Instance != null && MapManager.Instance != null)
            StageManager.Instance.OnStageFinished += () => MapManager.Instance.NodeFinished();

        // 3. MapManager가 새 노드에 들어갔을 때 -> StageManager에게 방 세팅하라고 알림
        if (MapManager.Instance != null && StageManager.Instance != null)
            MapManager.Instance.OnNodeEntered += (node) => StageManager.Instance.StartStage(node);

        isEventLinked = true;
        Debug.Log("[DebugConsole] 매니저 간 이벤트 구독 연결이 완료되었습니다.");
    }
}