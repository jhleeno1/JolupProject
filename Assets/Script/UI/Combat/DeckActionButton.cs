using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 덱 액션 버튼의 화면 표시와 선택 입력을 담당하는 전투 UI 컴포넌트입니다.
/// 액션 데이터의 이름, 요약 설명, 이미지, 코스트, 벨류를 버튼 내부에 표시하고 고정 설명창을 갱신합니다.
/// </summary>
public class DeckActionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>
    /// 버튼 내부에 표시할 액션 이름 텍스트입니다.
    /// </summary>
    [Header("UI 컴포넌트")]
    public TMP_Text actionNameText;

    /// <summary>
    /// 버튼 내부에 표시할 액션 요약 설명 텍스트입니다.
    /// </summary>
    public TMP_Text actionSimpleDescriptionText;

    /// <summary>
    /// 버튼 내부에 표시할 액션 이미지입니다.
    /// </summary>
    public Image actionImage;

    /// <summary>
    /// 버튼 내부에 표시할 코스트 텍스트입니다.
    /// </summary>
    public TMP_Text costText;

    /// <summary>
    /// 버튼 내부에 표시할 벨류 텍스트입니다.
    /// </summary>
    public TMP_Text valueText;

    /// <summary>
    /// 덱 액션 선택 입력을 받는 버튼 컴포넌트입니다.
    /// </summary>
    public Button actionButton;

    /// <summary>
    /// 액션 이름 데이터가 비어 있을 때 표시할 기본 이름입니다.
    /// </summary>
    private const string FallbackActionName = "이름 미지정 액션";

    /// <summary>
    /// 현재 버튼에 바인딩된 덱 액션입니다.
    /// </summary>
    private DeckAction currentAction;

    /// <summary>
    /// 액션을 장착할 소유 유닛입니다.
    /// </summary>
    private Unit ownerUnit;

    /// <summary>
    /// 버튼 선택 이후 상위 UI가 후속 표시 갱신을 수행하도록 알리는 이벤트입니다.
    /// </summary>
    public event System.Action<DeckAction> OnActionSelected;

    /// <summary>
    /// 버튼 참조와 프리팹 자식 UI 참조를 초기화합니다.
    /// </summary>
    private void Awake()
    {
        if (actionButton == null) actionButton = GetComponent<Button>();
        BindMissingReferences();
    }

    /// <summary>
    /// 덱 액션 데이터를 버튼 UI에 반영하고 선택 입력 이벤트를 연결합니다.
    /// </summary>
    /// <param name="action">표시할 덱 액션 데이터입니다.</param>
    /// <param name="owner">액션 선택 결과를 적용할 유닛입니다.</param>
    public void Setup(DeckAction action, Unit owner = null)
    {
        currentAction = action;
        ownerUnit = owner;

        Action baseAct = currentAction != null ? currentAction.baseAction : null;
        int currentCost = currentAction != null ? currentAction.currentCombatCost : 0;
        int currentValue = currentAction != null ? currentAction.currentCombatValue : 0;
        string actionName = GetActionName(baseAct);
        string description = GetActionDescription(baseAct, currentCost, currentValue);

        if (actionNameText != null)
            actionNameText.text = actionName;

        if (actionSimpleDescriptionText != null)
            actionSimpleDescriptionText.text = GetSimpleDescription(description);

        if (actionImage != null)
        {
            actionImage.sprite = baseAct != null ? baseAct.icon : null;
            actionImage.gameObject.SetActive(actionImage.sprite != null);
        }

        if (costText != null)
            costText.text = currentCost.ToString();

        if (valueText != null)
            valueText.text = currentValue.ToString();

        if (actionButton != null)
        {
            actionButton.interactable = true;
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(HandleClick);
        }
    }

    /// <summary>
    /// 버튼 클릭 시 액션 선택을 유닛에 전달하고 고정 설명창과 상위 UI를 갱신합니다.
    /// </summary>
    private void HandleClick()
    {
        if (currentAction != null && ownerUnit != null)
        {
            ownerUnit.EquipAction(currentAction);
        }

        if (currentAction != null)
        {
            ShowFixedActionInfo();
            OnActionSelected?.Invoke(currentAction);
        }
    }

    /// <summary>
    /// 포인터가 버튼에 진입할 때 고정 설명창에 현재 액션 정보를 표시합니다.
    /// </summary>
    /// <param name="eventData">Unity 이벤트 시스템에서 전달되는 포인터 이벤트 데이터입니다.</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowFixedActionInfo();
    }

    /// <summary>
    /// Unity 이벤트 시스템의 포인터 이탈 콜백 진입점입니다.
    /// </summary>
    /// <param name="eventData">Unity 이벤트 시스템에서 전달되는 포인터 이벤트 데이터입니다.</param>
    public void OnPointerExit(PointerEventData eventData)
    {
    }

    /// <summary>
    /// 전투 UI의 고정 액션 설명창에 현재 덱 액션의 상세 정보를 표시합니다.
    /// </summary>
    public void ShowFixedActionInfo()
    {
        if (currentAction == null || BattleUIManager.Instance == null)
            return;

        Action baseAct = currentAction.baseAction;
        if (baseAct == null)
            return;

        string desc = GetActionDescription(
            baseAct,
            currentAction.currentCombatCost,
            currentAction.currentCombatValue);

        BattleUIManager.Instance.ShowActionInfo(GetActionName(baseAct), desc, baseAct.icon);
    }

    /// <summary>
    /// 액션 데이터에서 화면 표시용 이름을 가져옵니다.
    /// </summary>
    /// <param name="baseAct">이름을 읽을 액션 데이터입니다.</param>
    /// <returns>화면에 표시할 액션 이름입니다.</returns>
    private static string GetActionName(Action baseAct)
    {
        if (baseAct == null)
            return FallbackActionName;

        if (!string.IsNullOrEmpty(baseAct.actionName))
            return baseAct.actionName;

        return !string.IsNullOrEmpty(baseAct.name) ? baseAct.name : FallbackActionName;
    }

    /// <summary>
    /// 액션 설명 템플릿에 현재 코스트와 벨류를 반영한 화면 표시용 설명을 만듭니다.
    /// </summary>
    /// <param name="baseAct">설명 템플릿을 가진 액션 데이터입니다.</param>
    /// <param name="cost">현재 전투 코스트입니다.</param>
    /// <param name="value">현재 전투 벨류입니다.</param>
    /// <returns>고정 설명창과 요약 설명에 사용할 액션 설명입니다.</returns>
    private static string GetActionDescription(Action baseAct, int cost, int value)
    {
        if (baseAct == null)
            return string.Empty;

        string description = baseAct.GetParsedDescription(cost, value);
        if (!string.IsNullOrEmpty(description))
            return description;

        string typeText = baseAct.type == ActionType.Attack ? "공격" : "수비";
        return $"종류: {typeText}\n코스트: {cost}\n벨류: {value}";
    }

    /// <summary>
    /// 버튼 내부에 맞는 첫 줄 요약 설명을 추출합니다.
    /// </summary>
    /// <param name="description">액션 상세 설명입니다.</param>
    /// <returns>버튼에 표시할 요약 설명입니다.</returns>
    private static string GetSimpleDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return string.Empty;

        int lineBreak = description.IndexOf('\n');
        return lineBreak >= 0 ? description.Substring(0, lineBreak).Trim() : description.Trim();
    }

    /// <summary>
    /// 프리팹에 배치된 자식 UI 오브젝트를 이름 기준으로 연결합니다.
    /// </summary>
    private void BindMissingReferences()
    {
        if (actionNameText == null)
            actionNameText = FindComponentInChildrenByName<TMP_Text>("[Text] Action Name");
        if (actionSimpleDescriptionText == null)
            actionSimpleDescriptionText = FindComponentInChildrenByName<TMP_Text>("[Text] Action Simple Description");
        if (actionImage == null)
            actionImage = FindComponentInChildrenByName<Image>("[Image] ActionImage");
        if (actionImage == null)
            actionImage = FindComponentInChildrenByName<Image>("[Image] Action Image");
        if (costText == null)
            costText = FindComponentInChildrenByName<TMP_Text>("[Text] Fatigue Text");
        if (valueText == null)
            valueText = FindComponentInChildrenByName<TMP_Text>("[Text] Value Text");
    }

    /// <summary>
    /// 지정한 이름을 가진 자식 오브젝트에서 요청한 컴포넌트를 찾습니다.
    /// </summary>
    /// <typeparam name="T">찾을 컴포넌트 타입입니다.</typeparam>
    /// <param name="childName">검색할 자식 오브젝트 이름입니다.</param>
    /// <returns>찾은 컴포넌트입니다.</returns>
    private T FindComponentInChildrenByName<T>(string childName) where T : Component
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName && child.TryGetComponent(out T component))
                return component;
        }

        return null;
    }
}
