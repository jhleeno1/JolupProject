using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DeckActionButton : MonoBehaviour
{
    [Header("UI Components")]
    public TMP_Text actionTypeText;
    public TMP_Text costText;
    public TMP_Text valueText;
    public Button actionButton;

    private DeckAction currentAction;
    private Unit ownerUnit;

    public event Action<DeckAction> OnActionSelected;

    private void Awake()
    {
        EnsureReferences();

        if (actionButton != null)
            actionButton.onClick.AddListener(HandleClick);
    }

    private void OnValidate()
    {
        EnsureReferences();
    }

    public void Setup(DeckAction action, Unit owner = null, bool? isAttackTurn = null)
    {
        currentAction = action;
        ownerUnit = owner;

        EnsureReferences();

        if (actionTypeText != null)
            actionTypeText.text = GetActionLabel(isAttackTurn);

        if (costText != null && currentAction != null)
            costText.text = $"코스트: {currentAction.currentCombatCost}";

        if (valueText != null && currentAction != null)
            valueText.text = $"값: {currentAction.currentCombatValue}";
    }

    private void HandleClick()
    {
        if (currentAction != null && ownerUnit != null)
            ownerUnit.EquipAction(currentAction);

        if (currentAction != null)
            OnActionSelected?.Invoke(currentAction);
    }

    private void EnsureReferences()
    {
        if (actionButton == null)
            actionButton = GetComponent<Button>();

        if (actionTypeText == null)
            actionTypeText = FindPrimaryText();

        if (costText == null)
            costText = FindTextByName("cost");

        if (valueText == null)
            valueText = FindTextByName("value");
    }

    private TMP_Text FindPrimaryText()
    {
        TMP_Text namedText = FindTextByName("action", "type", "label");
        if (namedText != null)
            return namedText;

        namedText = FindTextByName("text");
        if (namedText != null)
            return namedText;

        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
        return texts.Length == 1 ? texts[0] : null;
    }

    private TMP_Text FindTextByName(params string[] hints)
    {
        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
        {
            string objectName = text.gameObject.name;
            foreach (string hint in hints)
            {
                if (objectName.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return text;
            }
        }

        return null;
    }

    private string GetActionLabel(bool? isAttackTurn)
    {
        if (isAttackTurn.HasValue)
            return isAttackTurn.Value ? "Attack" : "Defense";

        return currentAction != null && currentAction.Type == ActionType.Attack ? "Attack" : "Defense";
    }
}
