using System.Collections;
using UnityEngine;

/// <summary>
/// 게임의 전체적인 흐름(스테이지 진행, 유닛 생성 등)을 통제하는 총괄 매니저입니다.
/// 로그라이크 특성에 맞춰 플레이어는 한 번만 생성하여 상태를 유지하고, 적은 매 층마다 새로 생성합니다.
/// </summary>
public class StageManager : Singleton<StageManager>
{

    [Header("진행 정보")]
    public int currentStage = 1; // 현재 플레이어가 위치한 층수

    [Header("등장할 적군 데이터 (임시)")]
    [Tooltip("향후 List<UnitData> 등으로 변경하여 층수마다 다른 적이 나오도록 확장할 수 있습니다.")]
    public UnitData stageEnemyData;

    protected override void Awake()
    {
        base.Awake();
    }

    void Start()
    {
        // 1. 게임 시작 시, 1층에 맞는 맵을 세팅하라고 MapManager에게 지시합니다.
        if (MapManager.Instance != null) 
            MapManager.Instance.UpdateMap(currentStage);

        // 유닛 생성과 초기화 로직은 TestLogic.Start() 내부의 SetupDummyData_ForTest()가 전담합니다.
        // StageManager는 유닛 세팅에 일절 간섭하지 않습니다.
    }

    /// <summary>
    /// TestLogic(전투 매니저)에서 적이 전멸했을 때 호출하는 함수입니다.
    /// 다음 스테이지로 넘어가는 코루틴을 실행합니다.
    /// </summary>
    public void StageClear()
    {
        TestLogic.Instance.UpdateDebugText($"Stage {currentStage} Cleared!");
        StartCoroutine(NextStageRoutine());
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
    /// 스테이지 클리어 후 잠시 대기했다가 다음 층을 준비하고 전투를 재개하는 코루틴입니다.
    /// </summary>
    IEnumerator NextStageRoutine()
    {
        // 플레이어가 승리의 여운을 느끼고 텍스트를 읽을 수 있도록 1.5초 대기
        yield return new WaitForSeconds(1.5f); 

        // 층수 증가
        currentStage++; 
        
        // 층수가 올랐으니 MapManager에게 맵을 바꿔야 하는지 확인하라고 알림
        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(currentStage);

        // 플레이어의 '일회성' 전투 상태(장착된 행동 등)를 깔끔하게 초기화
        // TODO: 이 초기화 로직은 차후 TestLogic이나 Unit_Player 내부의 ResetCombatState() 같은 메서드로 캡슐화하는 것이 좋습니다.
        foreach(var ally in TestLogic.Instance.field.allies)
        {
            ally.plannedAttackActions.Clear();
            ally.plannedDefenseActions.Clear();
            ally.isDefending = false;
        }

        // TestLogic의 ChangeEnemy 기능을 호출하여 알아서 기존 적을 지우고, 
        // 새로운 적을 스폰한 뒤 새로운 전투 루프를 재시작하도록 위임합니다.
        if (stageEnemyData != null)
        {
            TestLogic.Instance.ChangeEnemy(stageEnemyData, restartBattle: true);
        }
    }
}