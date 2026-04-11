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
            Debug.Log($"[예정된 행동 정보] 타입: {currentActionInstance.baseAction.type}, 소모 피로도: {currentActionInstance.currentCost}, 값: {currentActionInstance.currentValue}");
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 필요시 마우스가 빠져나갔을 때의 동작
    }
}
