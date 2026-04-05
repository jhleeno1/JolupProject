using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DeckActionButton : MonoBehaviour
{
    [Header("UI 컴포넌트")]
    public TMP_Text actionTypeText;
    public TMP_Text costText;
    public TMP_Text valueText;
    public Button actionButton;

    private DeckAction currentAction;
    private Unit ownerUnit; // 이 행동을 장착할 유닛 스크립트 참조

    // UI와 내부 로직을 분리하기 위한 이벤트
    // 버튼이 눌리면 이 이벤트를 통해 외부(Controller)로 선택된 행동 데이터를 전달합니다.
    public event System.Action<DeckAction> OnActionSelected;

    private void Awake()
    {
        if (actionButton == null)
            actionButton = GetComponent<Button>();

        if (actionTypeText == null)
            actionTypeText = GetComponentInChildren<TMP_Text>(true);

        if (actionButton != null)
            actionButton.onClick.AddListener(HandleClick);
    }

    // 외부에서 행동 데이터를 주입받아 UI를 업데이트하는 함수
    public void Setup(DeckAction action, bool isAttackTurn, Unit owner = null)
    {
        currentAction = action;
        ownerUnit = owner;

        if (actionTypeText != null)
            actionTypeText.text = isAttackTurn ? "Attack" : "Defense";

        if (costText != null)
            costText.text = $"코스트: {currentAction.currentCombatCost}";

        if (valueText != null)
            valueText.text = $"값: {currentAction.currentCombatValue}";
    }

    private void HandleClick()
    {
        // 버튼 클릭 시 유닛 스크립트에게 행동 장착(EquipAction)을 직접 실행시킵니다.
        if (currentAction != null && ownerUnit != null)
        {
            ownerUnit.EquipAction(currentAction);
        }

        if (currentAction != null)
            OnActionSelected?.Invoke(currentAction);
    }
}
