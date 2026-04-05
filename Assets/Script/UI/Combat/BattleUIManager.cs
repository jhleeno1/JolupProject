using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BattleUIManager : Singleton<BattleUIManager>
{
    [Header("UI 설정")]
    public TMP_Text combatDebugText;
    public TMP_Text stageText;
    public Transform deckContentObject;
    public GameObject deckActionButtonPrefab;
    public Button executeActionsButton;
    public TMP_Text plannedActionsText;

    protected override void Awake()
    {
        base.Awake();
    }

    void Start()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnCombatLogUpdated += UpdateDebugText;
            BattleManager.Instance.OnPlayerActionRequest += HandlePlayerActionRequest;
            BattleManager.Instance.OnPlayerActionCompleted += HandlePlayerActionFinished;
        }
    }

    void OnDestroy()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnCombatLogUpdated -= UpdateDebugText;
            BattleManager.Instance.OnPlayerActionRequest -= HandlePlayerActionRequest;
            BattleManager.Instance.OnPlayerActionCompleted -= HandlePlayerActionFinished;
        }
    }

    public void UpdateDebugText(string message)
    {
        if (combatDebugText != null)
            combatDebugText.text = message;
    }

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

    public void UpdateStageText(StageNodeRuntimeData nodeData)
    {
        if (stageText == null || nodeData == null)
            return;

        UpdateStageText(nodeData.StageNumber, nodeData.DisplayName);
    }

    public void GenerateDeckUI(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        if (deckContentObject == null || deckActionButtonPrefab == null) return;
        ClearDeckUI();

        // 공격 턴이면 공격 행동 목록을, 수비 턴이면 수비 행동 목록을 가져옵니다.
        List<DeckAction> actionsToShow = isAttackTurn ? playerUnit.attackActions : playerUnit.defenseActions;

        foreach (DeckAction action in actionsToShow)
        {
            GameObject btnObj = Instantiate(deckActionButtonPrefab, deckContentObject);
            DeckActionButton deckBtn = btnObj.GetComponent<DeckActionButton>();
            if (deckBtn != null)
            {
                deckBtn.Setup(action, isAttackTurn, playerUnit);
                deckBtn.OnActionSelected += (a) => UpdatePlannedActionsText(playerUnit, enemyUnit, isAttackTurn);
            }
        }

        UpdatePlannedActionsText(playerUnit, enemyUnit, isAttackTurn);
    }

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

    public void ClearDeckUI()
    {
        if (deckContentObject == null) return;
        foreach (Transform child in deckContentObject) Destroy(child.gameObject);

        if (plannedActionsText != null)
            plannedActionsText.text = "";
    }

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

    private void HandlePlayerActionRequest(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        GenerateDeckUI(playerUnit, enemyUnit, isAttackTurn);
        ShowExecuteButton(() => BattleManager.Instance.ConfirmPlayerAction());
    }

    private void HandlePlayerActionFinished()
    {
        ClearDeckUI();
        HideExecuteButton();
    }
}
