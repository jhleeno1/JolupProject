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
            
        // UI에 초기 스테이지 표시 (2026/03/23 추가)
        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(currentStage);

        // 유닛 생성과 초기화 로직은 TestLogic.Start() 내부의 SetupDummyData_ForTest()가 전담합니다.
        // StageManager는 유닛 세팅에 일절 간섭하지 않습니다.
    }

    /// <summary>
    /// TestLogic(전투 매니저)에서 적이 전멸했을 때 호출하는 함수입니다.
    /// 다음 스테이지로 넘어가는 코루틴을 실행합니다.
    /// </summary>
    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");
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
        Debug.Log($"[StageManager] Moving to Stage {currentStage}...");
        TestLogic.Instance.UpdateDebugText($"Entering Stage {currentStage}...");
        
        // 변경된 층수 UI에 반영 (2026/03/23 추가)
        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(currentStage);
        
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

        // 10층 단위 보상 스테이지 체크 (예: 10, 20, 30...)
        if (currentStage % 10 == 0)
        {
            StartCoroutine(RewardStageRoutine());
        }
        else
        {
            StartNormalBattle();
        }
    }

    /// <summary>
    /// 일반 전투 스테이지를 시작합니다.
    /// </summary>
    private void StartNormalBattle()
    {
        // TestLogic의 ChangeEnemy 기능을 호출하여 알아서 기존 적을 지우고, 
        // 새로운 적을 스폰한 뒤 새로운 전투 루프를 재시작하도록 위임합니다.
        if (stageEnemyData != null)
        {
            TestLogic.Instance.ChangeEnemy(stageEnemyData, restartBattle: true);
        }
    }

    /// <summary>
    /// 10층마다 진입하는 보상 및 회복 스테이지 루틴입니다.
    /// </summary>
    private IEnumerator RewardStageRoutine()
    {
        // 1. 상태 회복 로직 (모든 아군의 체력/상태 이상 등을 회복)
        // TODO: Unit 클래스 내부에 Heal()이나 FullHeal() 만들어 둠. 나중에는 상태 이상 회복 기능도 추가할 수 있도록 확장하면 좋을 듯.
        // StageManager.cs 의 RewardStageRoutine 코루틴 내부
        foreach (var ally in TestLogic.Instance.field.allies)
            {
                ally.FullHeal(); // 모든 아군의 상태를 완전 회복
            }
        Debug.Log($"[StageManager] Stage {currentStage} 진입 - 아군 상태 회복!");
        TestLogic.Instance.UpdateDebugText($"Stage {currentStage} - 휴식 및 보상 선택!");

        // 2. 3개 중 1개 보상 선택 UI 팝업 띄우기
        // TODO: RewardUIManager.Instance.ShowRewardPopup(rewardCount: 3);
        Debug.Log("[StageManager] 3개의 보상 중 1개를 선택할 때까지 대기합니다...");

        // 3. 플레이어가 보상을 선택할 때까지 대기 (임시로 3초 대기 처리)
        // TODO: UI에서 보상 선택 완료 플래그를 true로 바꿔줄 때까지 대기하도록 수정
        // 예: yield return new WaitUntil(() => RewardUIManager.Instance.IsRewardSelected);
        yield return new WaitForSeconds(3.0f); 

        Debug.Log("[StageManager] 보상 선택 완료! 다음 층으로 진입합니다.");
        TestLogic.Instance.UpdateDebugText("보상 획득 완료! 다음 스테이지 전투를 준비합니다.");
        yield return new WaitForSeconds(1.0f);

        // 4. 보상 스테이지 종료 후 다음 층(예: 11층)으로 이동 및 맵 갱신
        currentStage++;

        if (TestLogicUI.Instance != null)
            TestLogicUI.Instance.UpdateStageText(currentStage);

        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(currentStage);

        // 5. 다음 층 전투 바로 시작
        StartNormalBattle();
    }
}