using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class DeckActionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI 컴포넌트")]
    public TMP_Text actionTypeText;
    public TMP_Text costText;
    public TMP_Text valueText;
    public Button actionButton;

    private DeckAction currentAction;
    private Unit ownerUnit; // 이 행동을 장착할 유닛 스크립트 참조

    // UI와 내부 로직을 분리하기 위한 이벤트
    public event System.Action<DeckAction> OnActionSelected;

    private void Awake()
    {
        if (actionButton == null) actionButton = GetComponent<Button>();
    }

    // 외부에서 행동 데이터를 주입받아 UI를 업데이트하는 함수 (덱 표시용)
    public void Setup(DeckAction action, Unit owner = null)
    {
        currentAction = action;
        ownerUnit = owner;

        if (actionTypeText != null)
            actionTypeText.text = currentAction.Type == ActionType.Attack ? "공격" : "수비";

        if (costText != null)
            costText.text = $"코스트: {currentAction.currentCombatCost}";

        if (valueText != null)
            valueText.text = $"값: {currentAction.currentCombatValue}";

        if (actionButton != null)
        {
            actionButton.interactable = true;
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        if (currentAction != null && ownerUnit != null)
        {
            ownerUnit.EquipAction(currentAction);
        }

        if (currentAction != null)
            OnActionSelected?.Invoke(currentAction);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (currentAction != null)
        {
            Action baseAct = currentAction.baseAction;
            string desc = baseAct.GetParsedDescription(currentAction.currentCombatCost, currentAction.currentCombatValue);
            
            // 설명이 없는 경우 기본 정보 표시 (폴백)
            if (string.IsNullOrEmpty(desc))
            {
                string typeStr = baseAct.type == ActionType.Attack ? "공격" : "수비";
                desc = $"타입: {typeStr}\n코스트: {currentAction.currentCombatCost}\n값: {currentAction.currentCombatValue}";
            }

            string actName = string.IsNullOrEmpty(baseAct.actionName) ? "이름 없는 행동" : baseAct.actionName;

            if (BattleUIManager.Instance != null)
                BattleUIManager.Instance.ShowActionInfo(actName, desc, baseAct.icon);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.HideActionInfo();
    }
}
