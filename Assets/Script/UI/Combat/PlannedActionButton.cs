using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class PlannedActionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI 컴포넌트")]
    public TMP_Text actionTypeText;
    public TMP_Text costText;
    public TMP_Text valueText;
    public Button actionButton;

    private ActionInstance currentActionInstance;
    private Unit ownerUnit;
    private System.Action onCancelCallback;

    private void Awake()
    {
        if (actionButton == null) actionButton = GetComponent<Button>();
    }

    public void Setup(ActionInstance actionInstance, Unit owner, bool isInteractable, System.Action onCancel)
    {
        currentActionInstance = actionInstance;
        ownerUnit = owner;
        onCancelCallback = onCancel;

        if (actionTypeText != null)
            actionTypeText.text = actionInstance.baseAction.type == ActionType.Attack ? "공격" : "수비";

        if (costText != null)
            costText.text = $"코스트: {actionInstance.currentCost}";

        if (valueText != null)
            valueText.text = $"값: {actionInstance.currentValue}";

        if (actionButton != null)
        {
            actionButton.interactable = isInteractable;
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(HandleCancelClick);
        }
    }

    private void HandleCancelClick()
    {
        if (currentActionInstance != null && ownerUnit != null)
        {
            ownerUnit.UnequipAction(currentActionInstance);
        }

        onCancelCallback?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (currentActionInstance != null)
        {
            Action baseAct = currentActionInstance.baseAction;
            string desc = baseAct.GetParsedDescription(currentActionInstance.currentCost, currentActionInstance.currentValue);

            // 설명이 없는 경우 기본 정보 표시 (폴백)
            if (string.IsNullOrEmpty(desc))
            {
                string typeStr = baseAct.type == ActionType.Attack ? "공격" : "수비";
                desc = $"타입: {typeStr}\n코스트: {currentActionInstance.currentCost}\n값: {currentActionInstance.currentValue}";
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
