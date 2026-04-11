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
            Debug.Log($"[덱 행동 정보] 타입: {currentAction.Type}, 요구 피로도: {currentAction.currentCombatCost}, 값: {currentAction.currentCombatValue}");
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 필요시 추가 동작 구현
    }
}
