using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 예정 액션 버튼의 화면 표시와 취소 입력을 담당하는 전투 UI 컴포넌트입니다.
/// 액션 이미지와 이름을 버튼 내부에 표시하고 고정 설명창을 갱신합니다.
/// </summary>
public class PlannedActionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>
    /// 예정 행동 버튼이 비주얼 재생 중 표현할 상태입니다.
    /// </summary>
    public enum VisualState
    {
        /// <summary>
        /// 기본 예정 행동 표시 상태입니다.
        /// </summary>
        Default,

        /// <summary>
        /// 현재 비주얼에서 실행 중인 행동 표시 상태입니다.
        /// </summary>
        Current,

        /// <summary>
        /// 현재 비주얼에서 실행이 완료된 행동 표시 상태입니다.
        /// </summary>
        Completed,

        /// <summary>
        /// 현재 비주얼에서 실행을 대기 중인 행동 표시 상태입니다.
        /// </summary>
        Waiting
    }

    /// <summary>
    /// 버튼 내부에 표시할 액션 이름 텍스트입니다.
    /// </summary>
    [Header("UI 컴포넌트")]
    public TMP_Text actionNameText;

    /// <summary>
    /// 버튼 내부에 표시할 액션 이미지입니다.
    /// </summary>
    public Image actionImage;

    /// <summary>
    /// 아군과 적군의 플랜드 액션 소속을 구분하는 테두리 이미지입니다.
    /// </summary>
    public Image edgeImage;

    /// <summary>
    /// 예정 액션 취소 입력을 받는 버튼 컴포넌트입니다.
    /// </summary>
    public Button actionButton;

    /// <summary>
    /// 액션 이름 데이터가 비어 있을 때 표시할 기본 이름입니다.
    /// </summary>
    private const string FallbackActionName = "이름 미지정 액션";

    /// <summary>
    /// 현재 씬에서 사용 중인 아군 플랜드 액션 테두리 색상입니다.
    /// </summary>
    private static readonly Color PlayerEdgeColor = new Color(0.42611042f, 0.52234775f, 0.9748427f, 1f);

    /// <summary>
    /// 현재 씬에서 확인한 적군 플랜드 액션 테두리 색상입니다.
    /// </summary>
    private static readonly Color EnemyEdgeColor = new Color(0.57861626f, 0f, 0f, 1f);

    /// <summary>
    /// 비주얼 재생 중 현재 실행 중인 행동을 나타내는 테두리 색상입니다.
    /// </summary>
    private static readonly Color CurrentEdgeColor = new Color(1f, 0.82f, 0.25f, 1f);

    /// <summary>
    /// 비주얼 재생 중 실행 완료된 행동을 나타내는 테두리 색상입니다.
    /// </summary>
    private static readonly Color CompletedEdgeColor = new Color(0.35f, 0.85f, 0.55f, 1f);

    /// <summary>
    /// 비주얼 재생 중 실행 대기 행동을 나타내는 투명도입니다.
    /// </summary>
    private const float WaitingAlpha = 0.35f;

    /// <summary>
    /// 비주얼 재생 중 실행 완료 행동을 나타내는 투명도입니다.
    /// </summary>
    private const float CompletedAlpha = 0.65f;

    /// <summary>
    /// 비주얼 재생 중 현재 실행 행동을 나타내는 크기 배율입니다.
    /// </summary>
    private const float CurrentScaleMultiplier = 1.12f;

    /// <summary>
    /// 현재 버튼에 바인딩된 예정 액션 인스턴스입니다.
    /// </summary>
    private ActionInstance currentActionInstance;

    /// <summary>
    /// 예정 액션 취소 결과를 적용할 소유 유닛입니다.
    /// </summary>
    private Unit ownerUnit;

    /// <summary>
    /// 현재 버튼이 플레이어 입력을 받을 수 있는지 나타내는 값입니다.
    /// </summary>
    private bool isActionInteractable;

    /// <summary>
    /// 기본 상태에서 사용할 테두리 색상입니다.
    /// </summary>
    private Color defaultEdgeColor = Color.white;

    /// <summary>
    /// 기본 상태에서 사용할 RectTransform 크기입니다.
    /// </summary>
    private Vector3 defaultLocalScale = Vector3.one;

    /// <summary>
    /// 비주얼 재생 상태에서 취소 입력을 잠그는 값입니다.
    /// </summary>
    private bool isVisualLocked;

    /// <summary>
    /// 예정 액션 취소 이후 상위 UI가 후속 표시 갱신을 수행하도록 호출하는 콜백입니다.
    /// </summary>
    private System.Action onCancelCallback;

    /// <summary>
    /// 현재 버튼에 연결된 예정 행동 인스턴스입니다.
    /// </summary>
    public ActionInstance CurrentActionInstance => currentActionInstance;

    /// <summary>
    /// 버튼 참조와 프리팹 자식 UI 참조를 초기화합니다.
    /// </summary>
    private void Awake()
    {
        if (actionButton == null) actionButton = GetComponent<Button>();
        defaultLocalScale = transform.localScale;
        BindMissingReferences();
    }

    /// <summary>
    /// 예정 액션 데이터를 버튼 UI에 반영하고 취소 입력 이벤트를 연결합니다.
    /// </summary>
    /// <param name="actionInstance">표시할 예정 액션 인스턴스입니다.</param>
    /// <param name="owner">예정 액션 취소 결과를 적용할 유닛입니다.</param>
    /// <param name="isInteractable">버튼 상호작용 가능 여부입니다.</param>
    /// <param name="onCancel">취소 이후 실행할 UI 갱신 콜백입니다.</param>
    public void Setup(ActionInstance actionInstance, Unit owner, bool isInteractable, System.Action onCancel)
    {
        currentActionInstance = actionInstance;
        ownerUnit = owner;
        onCancelCallback = onCancel;
        isActionInteractable = isInteractable;

        Action baseAct = actionInstance != null ? actionInstance.baseAction : null;
        string actionName = GetActionName(baseAct);

        if (actionNameText != null)
            actionNameText.text = actionName;

        if (actionImage != null)
        {
            actionImage.sprite = baseAct != null ? baseAct.icon : null;
            actionImage.gameObject.SetActive(actionImage.sprite != null);
        }

        if (edgeImage != null)
        {
            defaultEdgeColor = isInteractable ? PlayerEdgeColor : EnemyEdgeColor;
            edgeImage.color = isInteractable ? PlayerEdgeColor : EnemyEdgeColor;
        }

        if (actionButton != null)
        {
            actionButton.interactable = isInteractable;
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(HandleCancelClick);
        }

        SetVisualState(VisualState.Default);
    }

    /// <summary>
    /// 비주얼 재생 흐름에 맞춰 예정 행동 버튼의 표시 상태를 전환합니다.
    /// </summary>
    /// <param name="visualState">적용할 비주얼 표시 상태입니다.</param>
    public void SetVisualState(VisualState visualState)
    {
        isVisualLocked = visualState != VisualState.Default;

        if (edgeImage != null)
            edgeImage.color = ResolveEdgeColor(visualState);

        SetGraphicAlpha(actionNameText, ResolveAlpha(visualState));
        SetGraphicAlpha(actionImage, ResolveAlpha(visualState));
        SetGraphicAlpha(edgeImage, 1f);
        ApplyScale(visualState);

        if (actionButton != null)
            actionButton.interactable = isActionInteractable;
    }

    /// <summary>
    /// 비주얼 표시 상태에 맞는 테두리 색상을 반환합니다.
    /// </summary>
    /// <param name="visualState">조회할 비주얼 표시 상태입니다.</param>
    /// <returns>버튼 테두리에 적용할 색상입니다.</returns>
    private Color ResolveEdgeColor(VisualState visualState)
    {
        switch (visualState)
        {
            case VisualState.Current:
                return CurrentEdgeColor;
            case VisualState.Completed:
                return CompletedEdgeColor;
            default:
                return defaultEdgeColor;
        }
    }

    /// <summary>
    /// 비주얼 표시 상태에 맞는 본문 투명도를 반환합니다.
    /// </summary>
    /// <param name="visualState">조회할 비주얼 표시 상태입니다.</param>
    /// <returns>버튼 본문 그래픽에 적용할 투명도입니다.</returns>
    private float ResolveAlpha(VisualState visualState)
    {
        switch (visualState)
        {
            case VisualState.Waiting:
                return WaitingAlpha;
            case VisualState.Completed:
                return CompletedAlpha;
            default:
                return 1f;
        }
    }

    /// <summary>
    /// 비주얼 표시 상태에 맞는 버튼 크기를 적용합니다.
    /// </summary>
    /// <param name="visualState">적용할 비주얼 표시 상태입니다.</param>
    private void ApplyScale(VisualState visualState)
    {
        transform.localScale = visualState == VisualState.Current
            ? defaultLocalScale * CurrentScaleMultiplier
            : defaultLocalScale;
    }

    /// <summary>
    /// UI 그래픽의 투명도를 설정합니다.
    /// </summary>
    /// <param name="graphic">투명도를 적용할 그래픽입니다.</param>
    /// <param name="alpha">적용할 투명도입니다.</param>
    private void SetGraphicAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null)
            return;

        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    /// <summary>
    /// 버튼 클릭 시 예정 액션 취소를 유닛에 전달하고 상위 UI 갱신 콜백을 호출합니다.
    /// </summary>
    private void HandleCancelClick()
    {
        if (isVisualLocked)
            return;

        if (currentActionInstance != null && ownerUnit != null)
        {
            ownerUnit.UnequipAction(currentActionInstance);
        }

        onCancelCallback?.Invoke();
    }

    /// <summary>
    /// 포인터가 버튼에 진입할 때 고정 설명창에 현재 예정 액션 정보를 표시합니다.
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
    /// 전투 UI의 고정 액션 설명창에 현재 예정 액션의 상세 정보를 표시합니다.
    /// </summary>
    private void ShowFixedActionInfo()
    {
        if (currentActionInstance == null || BattleUIManager.Instance == null)
            return;

        Action baseAct = currentActionInstance.baseAction;
        if (baseAct == null)
            return;

        string desc = GetActionDescription(
            baseAct,
            currentActionInstance.currentCost,
            currentActionInstance.currentValue);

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
    /// <param name="cost">현재 예정 액션 코스트입니다.</param>
    /// <param name="value">현재 예정 액션 벨류입니다.</param>
    /// <returns>고정 설명창에 사용할 액션 설명입니다.</returns>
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
    /// 프리팹에 배치된 자식 UI 오브젝트를 이름 기준으로 연결합니다.
    /// </summary>
    private void BindMissingReferences()
    {
        if (actionNameText == null)
            actionNameText = FindComponentInChildrenByName<TMP_Text>("[Text] Action Name");
        if (actionImage == null)
            actionImage = FindComponentInChildrenByName<Image>("[Image] Action Image");
        if (actionImage == null)
            actionImage = FindComponentInChildrenByName<Image>("[Image] ActionImage");
        if (edgeImage == null)
            edgeImage = FindComponentInChildrenByName<Image>("[Image] Edge");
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
