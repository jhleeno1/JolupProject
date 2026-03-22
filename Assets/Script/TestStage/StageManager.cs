using System.Collections;
using UnityEngine;

/// <summary>
/// 게임의 전체적인 흐름(스테이지 진행, 유닛 생성 등)을 통제하는 총괄 매니저입니다.
/// 로그라이크 특성에 맞춰 플레이어는 한 번만 생성하여 상태를 유지하고, 적은 매 층마다 새로 생성합니다.
/// </summary>
public class StageManager : Singleton<StageManager>
{
    // 이 스테이지(방)에서의 처리가 끝났음을 알리는 이벤트
    public event System.Action OnStageFinished;

    [Header("진행 정보")]
    public int currentStage = 1; // 현재 플레이어가 위치한 층수

    [Header("등장할 적군 데이터 (임시)")]
    [Tooltip("향후 List<UnitData> 등으로 변경하여 층수마다 다른 적이 나오도록 확장할 수 있습니다.")]
    public UnitData stageEnemyData;

    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>
    /// TestLogic(전투 매니저)에서 적이 전멸했을 때 호출하는 함수입니다.
    /// </summary>
    public void StageClear()
    {
        TestLogic.Instance.UpdateDebugText($"Stage {currentStage} Cleared!");

        // 플레이어의 전투 상태 초기화
        foreach(var ally in TestLogic.Instance.field.allies)
        {
            ally.ResetCombatState();
        }

        // 모든 보상 등 처리가 끝났다고 가정하고 이벤트 발생
        OnStageFinished?.Invoke();
    }

    /// <summary>
    /// TestLogic(전투 매니저)에서 아군이 전멸했을 때 호출하는 함수입니다.
    /// </summary>
    public void GameOver()
    {
        TestLogic.Instance.UpdateDebugText("Player Dead. Game Over!");
        // 차후 여기에 패배 UI 팝업, 메인 화면으로 돌아가기 등의 로직을 추가하면 됩니다.
    }

    /// <summary>
    /// 이벤트 구독자를 통해 MapManager 등으로부터 전달받은 노드 정보를 바탕으로 전투를 시작합니다.
    /// </summary>
    public void StartStage(MapNode node)
    {
        currentStage = node.nodeIndex + 1; // UI 표시 등을 위한 현재 층수 동기화

        if (stageEnemyData != null)
        {
            TestLogic.Instance.ChangeEnemy(stageEnemyData, restartBattle: true);
            Debug.Log($"[StageManager] {currentStage}층 전투 세팅 완료 및 시작.");
        }
    }
}