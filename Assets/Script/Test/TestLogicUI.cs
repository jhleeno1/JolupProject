using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TestLogicUI : Singleton<TestLogicUI>
{

    [Header("UI 설정")]
    public TMP_Text combatDebugText;
    public TMP_Text stageText; // 현재 스테이지를 표시할 텍스트
    public Transform deckContentObject; // 덱 버튼들이 생성될 부모 컨테이너
    public GameObject deckActionButtonPrefab; // 생성할 덱 버튼 프리팹
    public Button executeActionsButton; // 행동 장착 완료 후 실행 버튼
    public TMP_Text plannedActionsText; // 임시: 현재 장착된 행동 목록 표시용 텍스트

    protected override void Awake()
    {
        base.Awake();
    }

    void Start()
    {
        if (TestLogic.Instance != null)
        {
            TestLogic.Instance.OnCombatLogUpdated += UpdateDebugText;
            TestLogic.Instance.OnPlayerActionRequest += HandlePlayerActionRequest;
            TestLogic.Instance.OnPlayerActionCompleted += HandlePlayerActionFinished;
        }
    }

    void OnDestroy()
    {
        if (TestLogic.Instance != null)
        {
            TestLogic.Instance.OnCombatLogUpdated -= UpdateDebugText;
            TestLogic.Instance.OnPlayerActionRequest -= HandlePlayerActionRequest;
            TestLogic.Instance.OnPlayerActionCompleted -= HandlePlayerActionFinished;
        }
    }

    public void UpdateDebugText(string message)
    {
        if (combatDebugText != null)
            combatDebugText.text = message;
    }

    // 스테이지 텍스트를 갱신합니다.
    public void UpdateStageText(int stage)
    {
        if (stageText != null)
            stageText.text = $"Stage {stage}";
    }

    public void UpdateStageText(int stage, string nodeLabel)
    {
        if (stageText == null)
            return;

        if (string.IsNullOrWhiteSpace(nodeLabel))
            stageText.text = $"Stage {stage}";
        else
            stageText.text = $"Stage {stage} - {nodeLabel}";
    }

    // 상황에 맞는 덱 버튼들을 화면에 표시하는 헬퍼 함수
    public void GenerateDeckUI(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        if (deckContentObject == null || deckActionButtonPrefab == null) return;
        ClearDeckUI();

        // 공격 턴이면 공격 행동 목록을, 수비 턴이면 수비 행동 목록을 가져옵니다.
        List<Action> actionsToShow = isAttackTurn ? playerUnit.attackActions : playerUnit.defenseActions;

        foreach (Action action in actionsToShow)
        {
            GameObject btnObj = Instantiate(deckActionButtonPrefab, deckContentObject);
            DeckActionButton deckBtn = btnObj.GetComponent<DeckActionButton>();
            if (deckBtn != null) 
            {
                deckBtn.Setup(action, playerUnit);
                // 버튼 클릭 시 텍스트도 같이 갱신되도록 이벤트 구독
                deckBtn.OnActionSelected += (a) => UpdatePlannedActionsText(playerUnit, enemyUnit, isAttackTurn);
            }
        }

        // 덱 생성 시 초기 텍스트 출력
        UpdatePlannedActionsText(playerUnit, enemyUnit, isAttackTurn);
    }

    // 장착된 예정 행동들을 텍스트로 업데이트
    public void UpdatePlannedActionsText(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        if (plannedActionsText == null) return;

        List<ActionInstance> playerPlanned = isAttackTurn ? playerUnit.plannedAttackActions : playerUnit.plannedDefenseActions;
        string text = isAttackTurn ? $"<color=#FF6347><b>[{playerUnit.unitName}의 예정된 공격]</b></color>\n" : $"<color=#4682B4><b>[{playerUnit.unitName}의 예정된 수비]</b></color>\n";

        if (playerPlanned.Count == 0) text += "장착된 행동 없음\n";
        else
        {
            foreach (var a in playerPlanned) text += $"[{a.baseAction.type}: {a.currentValue}]\n";
        }
        
        text += "\n";
        
        List<ActionInstance> enemyPlanned = isAttackTurn ? enemyUnit.plannedDefenseActions : enemyUnit.plannedAttackActions;
        string enemyActionType = isAttackTurn ? "수비" : "공격";
        string enemyColor = isAttackTurn ? "#4682B4" : "#FF6347";
        text += $"<color={enemyColor}><b>[{enemyUnit.unitName}의 예정된 {enemyActionType}]</b></color>\n";

        if (enemyPlanned.Count == 0) text += "장착된 행동 없음";
        else
        {
            foreach (var a in enemyPlanned) text += $"[{a.baseAction.type}: {a.currentValue}]\n";
        }
        
        plannedActionsText.text = text;
    }

    // 덱 버튼 초기화
    public void ClearDeckUI()
    {
        if (deckContentObject == null) return;
        foreach (Transform child in deckContentObject) Destroy(child.gameObject);
        
        if (plannedActionsText != null)
            plannedActionsText.text = "";
    }

    // 실행 버튼 표시 및 이벤트 연결
    public void ShowExecuteButton(UnityEngine.Events.UnityAction onClickAction)
    {
        if (executeActionsButton != null)
        {
            executeActionsButton.gameObject.SetActive(true);
            executeActionsButton.onClick.RemoveAllListeners();
            executeActionsButton.onClick.AddListener(onClickAction);
        }
    }

    public void HideExecuteButton()
    {
        if (executeActionsButton != null)
            executeActionsButton.gameObject.SetActive(false);
    }

    // TestLogic에서 행동 장착이 필요할 때 호출되는 이벤트 핸들러
    private void HandlePlayerActionRequest(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        GenerateDeckUI(playerUnit, enemyUnit, isAttackTurn);
        ShowExecuteButton(() => TestLogic.Instance.ConfirmPlayerAction());
    }

    // TestLogic에서 턴이 넘어갔을 때 호출되는 이벤트 핸들러
    private void HandlePlayerActionFinished()
    {
        ClearDeckUI();
        HideExecuteButton();
    }
}
