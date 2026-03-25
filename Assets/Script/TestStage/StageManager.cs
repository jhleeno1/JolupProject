using System.Collections;
using System.Collections.Generic;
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

    [Header("보상 UI")]
    [SerializeField] private RewardUIManager rewardUIManager;

    [Header("보상 수치 설정")]
    [SerializeField] private int rewardMaxHpIncrease = 10;
    [SerializeField] private int rewardAttackIncrease = 2;
    [SerializeField] private int rewardDefenseIncrease = 2;
    [SerializeField] private int rewardSpeedIncrease = 1;
    [SerializeField] private int rewardRandomAllyAttackIncrease = 4;
    [SerializeField] private int rewardNextBattleShieldAmount = 12;

    private bool rewardSelectionCompleted;
    private RewardOption selectedRewardOption;

    protected override void Awake()
    {
        base.Awake();
    }

<<<<<<< HEAD
=======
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

>>>>>>> stageUI_add
    /// <summary>
    /// TestLogic(전투 매니저)에서 적이 전멸했을 때 호출하는 함수입니다.
    /// </summary>
    public void StageClear()
    {
        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");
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

<<<<<<< HEAD
        if (stageEnemyData != null)
        {
            TestLogic.Instance.ChangeEnemy(stageEnemyData, restartBattle: true);
            Debug.Log($"[StageManager] {currentStage}층 전투 세팅 완료 및 시작.");
=======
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
        ResetAlliesForNextBattle();

        // 10층 단위 보상 스테이지 체크 (예: 10, 20, 30...)
        if (currentStage % 10 == 0)
        {
            yield return StartCoroutine(RewardStageRoutine());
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
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic 인스턴스를 찾지 못해 전투를 시작할 수 없습니다.");
            return;
        }

        PrepareAlliesForBattleStart();

        // TestLogic의 ChangeEnemy 기능을 호출하여 알아서 기존 적을 지우고, 
        // 새로운 적을 스폰한 뒤 새로운 전투 루프를 재시작하도록 위임합니다.
        if (stageEnemyData != null)
        {
            testLogic.ChangeEnemy(stageEnemyData, restartBattle: true);
        }
        else
        {
            Debug.LogWarning("[StageManager] stageEnemyData가 비어 있어 다음 일반 전투를 시작하지 못했습니다.");
>>>>>>> stageUI_add
        }
    }

    /// <summary>
    /// 10층마다 진입하는 보상 및 회복 스테이지 루틴입니다.
    /// </summary>
    private IEnumerator RewardStageRoutine()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null)
        {
            Debug.LogWarning("[StageManager] TestLogic 인스턴스가 없어 보상 스테이지를 진행할 수 없습니다.");
            yield break;
        }

        // 1. 상태 회복 로직 (모든 아군의 체력/상태 이상 등을 회복)
        foreach (var ally in GetAliveAllies())
        {
            ally.FullHeal(); // 모든 아군의 상태를 완전 회복
        }
        Debug.Log($"[StageManager] Stage {currentStage} 진입 - 아군 상태 회복!");
        testLogic.UpdateDebugText($"Stage {currentStage} - 휴식 및 보상 선택!");

        // 2. 3개 중 1개 보상 선택 UI 팝업 띄우기
        rewardSelectionCompleted = false;
        selectedRewardOption = null;

        List<RewardOption> rewardOptions = GenerateRandomRewardOptions(3);
        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();

        if (popupManager != null && popupManager.IsReady && rewardOptions.Count > 0)
        {
            popupManager.ShowRewardPopup(rewardOptions, HandleRewardSelected);
            Debug.Log("[StageManager] 3개의 보상 중 1개를 선택할 때까지 대기합니다...");
            yield return new WaitUntil(() => rewardSelectionCompleted);
        }
        else
        {
            Debug.LogWarning("[StageManager] RewardUIManager 또는 보상 목록이 준비되지 않아 첫 번째 보상을 자동 적용합니다.");
            if (rewardOptions.Count > 0)
            {
                ApplyReward(rewardOptions[0]);
            }
            rewardSelectionCompleted = true;
        }

        Debug.Log("[StageManager] 보상 선택 완료! 다음 층으로 진입합니다.");
        testLogic.UpdateDebugText("보상 획득 완료! 다음 스테이지 전투를 준비합니다.");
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

    private void HandleRewardSelected(RewardOption rewardOption)
    {
        if (rewardSelectionCompleted) return;

        selectedRewardOption = rewardOption;
        ApplyReward(rewardOption);

        RewardUIManager popupManager = rewardUIManager != null ? rewardUIManager : FindFirstObjectByType<RewardUIManager>();
        if (popupManager != null)
            popupManager.HideRewardPopup();

        rewardSelectionCompleted = true;
    }

    private void ApplyReward(RewardOption rewardOption)
    {
        if (rewardOption == null)
        {
            Debug.LogWarning("[StageManager] 선택된 보상 데이터가 null입니다.");
            return;
        }

        List<Unit> allies = GetAliveAllies();
        if (allies.Count == 0)
        {
            Debug.LogWarning("[StageManager] 보상을 적용할 살아있는 아군이 없습니다.");
            return;
        }

        switch (rewardOption.rewardType)
        {
            case RewardType.IncreaseMaxHpAll:
                foreach (Unit ally in allies) ally.IncreaseMaxHp(rewardOption.amount);
                break;

            case RewardType.IncreaseAttackAll:
                foreach (Unit ally in allies) ally.IncreaseAttackPower(rewardOption.amount);
                break;

            case RewardType.IncreaseDefenseAll:
                foreach (Unit ally in allies) ally.IncreaseDefensePower(rewardOption.amount);
                break;

            case RewardType.IncreaseSpeedAll:
                foreach (Unit ally in allies) ally.IncreaseSpeed(rewardOption.amount);
                break;

            case RewardType.RandomAllyBonus:
                Unit randomAlly = allies[Random.Range(0, allies.Count)];
                randomAlly.IncreaseAttackPower(rewardOption.amount);
                randomAlly.Heal(rewardOption.secondaryAmount);
                Debug.Log($"[StageManager] 랜덤 아군 보너스 적용 대상: {randomAlly.unitName}");
                break;

            case RewardType.NextBattleShieldAll:
                foreach (Unit ally in allies) ally.AddPendingBattleShield(rewardOption.amount);
                break;

            case RewardType.ResourcePlaceholder:
                Debug.Log($"[StageManager] 자원 보상 확장 포인트: {rewardOption.amount} {rewardOption.resourceKey}");
                break;
        }

        Debug.Log($"[StageManager] 보상 적용 완료: {rewardOption.title}");
        if (TestLogic.Instance != null)
            TestLogic.Instance.UpdateDebugText($"{rewardOption.title} 적용 완료!");
    }

    private List<RewardOption> GenerateRandomRewardOptions(int count)
    {
        List<RewardOption> rewardPool = BuildRewardPool();
        List<RewardOption> selectedOptions = new List<RewardOption>();
        int selectCount = Mathf.Min(count, rewardPool.Count);

        for (int i = 0; i < selectCount; i++)
        {
            int randomIndex = Random.Range(0, rewardPool.Count);
            selectedOptions.Add(rewardPool[randomIndex]);
            rewardPool.RemoveAt(randomIndex);
        }

        return selectedOptions;
    }

    private List<RewardOption> BuildRewardPool()
    {
        return new List<RewardOption>
        {
            new RewardOption(
                RewardType.IncreaseMaxHpAll,
                "전체 최대 체력 증가",
                $"아군 전체의 최대 체력이 {rewardMaxHpIncrease} 증가하고, 증가한 만큼 즉시 회복합니다.",
                rewardMaxHpIncrease),
            new RewardOption(
                RewardType.IncreaseAttackAll,
                "전체 공격력 증가",
                $"아군 전체의 공격 행동 값이 영구적으로 {rewardAttackIncrease} 증가합니다.",
                rewardAttackIncrease),
            new RewardOption(
                RewardType.IncreaseDefenseAll,
                "전체 방어력 증가",
                $"아군 전체의 방어 행동 값이 영구적으로 {rewardDefenseIncrease} 증가합니다.",
                rewardDefenseIncrease),
            new RewardOption(
                RewardType.IncreaseSpeedAll,
                "전체 속도 증가",
                $"아군 전체의 속도가 {rewardSpeedIncrease} 증가합니다.",
                rewardSpeedIncrease),
            new RewardOption(
                RewardType.RandomAllyBonus,
                "랜덤 아군 추가 버프",
                $"랜덤 아군 1명의 공격 행동 값이 {rewardRandomAllyAttackIncrease} 증가하고 체력을 5 회복합니다.",
                rewardRandomAllyAttackIncrease,
                5),
            new RewardOption(
                RewardType.NextBattleShieldAll,
                "다음 전투 보호막",
                $"다음 전투 시작 시 아군 전체에게 보호막 {rewardNextBattleShieldAmount}를 부여합니다.",
                rewardNextBattleShieldAmount)
        };
    }

    private List<Unit> GetAliveAllies()
    {
        List<Unit> allies = new List<Unit>();
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return allies;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                allies.Add(ally);
        }

        return allies;
    }

    private void ResetAlliesForNextBattle()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ResetCombatStateForNewBattle();
        }
    }

    private void PrepareAlliesForBattleStart()
    {
        TestLogic testLogic = TestLogic.Instance;
        if (testLogic == null || testLogic.field == null || testLogic.field.allies == null)
            return;

        foreach (Unit ally in testLogic.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ApplyPendingBattleStartEffects();
        }
    }
}
