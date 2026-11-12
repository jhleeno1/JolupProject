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
    /// 행동 중앙에 반투명하게 겹쳐 보이는 행동값 텍스트입니다. 비어 있으면 실행 중에 자동으로 만듭니다.
    /// </summary>
    [Header("행동값 표시")]
    public TMP_Text valueOverlayText;

    /// <summary>
    /// 행동값 숫자의 기본 투명도입니다.
    /// </summary>
    [Range(0f, 1f)] public float valueOverlayAlpha = 0.62f;

    /// <summary>
    /// 행동값 숫자가 은은하게 숨쉬듯 밝아졌다 어두워지는 폭입니다.
    /// </summary>
    [Range(0f, 0.5f)] public float valueOverlayPulse = 0.12f;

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

    /// <summary>행동값 텍스트에 마지막으로 표시한 값입니다.</summary>
    private int shownValue = int.MinValue;

    /// <summary>값이 바뀌었을 때 숫자를 잠깐 키웠다 되돌리는 연출 진행도입니다.</summary>
    private float valuePunch;

    /// <summary>상태(대기/완료/실행 중)에 따라 행동값 숫자에 곱하는 투명도입니다.</summary>
    private float valueStateAlpha = 1f;

    /// <summary>숨쉬기 연출이 버튼마다 어긋나도록 주는 위상입니다.</summary>
    private float valuePhase;

    /// <summary>행동값 숫자에 쓰는 보랏빛 발광 머티리얼(공유)입니다.</summary>
    private static Material valueOverlayMaterial;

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

        EnsureValueOverlay();
        shownValue = int.MinValue;
        RefreshValueOverlay(false);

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

        valueStateAlpha = visualState == VisualState.Waiting ? 0.45f
            : visualState == VisualState.Completed ? 0.5f
            : visualState == VisualState.Current ? 1.25f
            : 1f;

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

        // 이 순서의 합까지 진행했을 때 흐름이 어떻게 변할지 흐름 바에 미리 보여 줍니다.
        if (FlowBarUI.Instance != null)
            FlowBarUI.Instance.PreviewUntil(GetScheduleIndex());
    }

    /// <summary>
    /// Unity 이벤트 시스템의 포인터 이탈 콜백 진입점입니다.
    /// </summary>
    /// <param name="eventData">Unity 이벤트 시스템에서 전달되는 포인터 이벤트 데이터입니다.</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (FlowBarUI.Instance != null)
            FlowBarUI.Instance.ClearPreview();
    }

    /// <summary>
    /// 스케줄표에서 이 버튼이 몇 번째 순서인지 찾습니다. (아군 줄과 적 줄 모두 같은 순서 번호를 씁니다)
    /// </summary>
    private int GetScheduleIndex()
    {
        BattleUIManager ui = BattleUIManager.Instance;
        if (ui == null)
            return -1;

        for (int i = 0; i < ui.PlayerPlannedActionButtons.Count; i++)
            if (ui.PlayerPlannedActionButtons[i] == this)
                return i;

        for (int i = 0; i < ui.EnemyPlannedActionButtons.Count; i++)
            if (ui.EnemyPlannedActionButtons[i] == this)
                return i;

        return -1;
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
    /// 행동값이 바뀌면 숫자를 갱신하고, 숫자가 은은하게 숨쉬도록 투명도를 조절합니다.
    /// </summary>
    private void Update()
    {
        if (valueOverlayText == null)
            return;

        RefreshValueOverlay(true);

        float t = Time.unscaledTime * 1.6f + valuePhase;
        Color c = valueOverlayText.color;
        c.a = Mathf.Clamp01(valueOverlayAlpha * valueStateAlpha + Mathf.Sin(t) * valueOverlayPulse);
        valueOverlayText.color = c;

        if (valuePunch > 0f)
        {
            valuePunch = Mathf.Max(0f, valuePunch - Time.unscaledDeltaTime * 4f);
            float k = 1f + 0.35f * valuePunch * valuePunch;
            valueOverlayText.rectTransform.localScale = new Vector3(k, k, 1f);
        }
    }

    /// <summary>
    /// 현재 행동 인스턴스의 값을 숫자에 반영합니다.
    /// </summary>
    /// <param name="punchOnChange">값이 바뀌었을 때 커졌다 줄어드는 연출을 줄지 여부입니다.</param>
    private void RefreshValueOverlay(bool punchOnChange)
    {
        if (valueOverlayText == null)
            return;

        bool hasValue = currentActionInstance != null;
        if (valueOverlayText.gameObject.activeSelf != hasValue)
            valueOverlayText.gameObject.SetActive(hasValue);
        if (!hasValue)
            return;

        int value = currentActionInstance.currentValue;
        if (value == shownValue)
            return;

        if (punchOnChange && shownValue != int.MinValue)
            valuePunch = 1f;
        shownValue = value;
        valueOverlayText.text = value.ToString();
    }

    /// <summary>
    /// 행동값 숫자 텍스트를 버튼 중앙 맨 위에 만듭니다. 입력은 받지 않아 취소 클릭을 막지 않습니다.
    /// </summary>
    private void EnsureValueOverlay()
    {
        if (valueOverlayText == null)
        {
            Transform existing = transform.Find("[Text] Action Value");
            if (existing != null)
                valueOverlayText = existing.GetComponent<TMP_Text>();
        }

        if (valueOverlayText == null)
        {
            GameObject go = new GameObject("[Text] Action Value", typeof(RectTransform));
            go.layer = gameObject.layer;
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);

            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            if (actionNameText != null && actionNameText.font != null)
                text.font = actionNameText.font;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = 64f;
            text.fontStyle = FontStyles.Bold | FontStyles.Italic;
            text.characterSpacing = 6f;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;

            // 위는 옅은 라일락, 아래는 푸른 보랏빛으로 번지는 그라데이션
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(
                new Color(0.96f, 0.88f, 1f, 1f), new Color(0.82f, 0.92f, 1f, 1f),
                new Color(0.55f, 0.62f, 1f, 1f), new Color(0.72f, 0.48f, 1f, 1f));
            text.color = Color.white;

            Material mat = GetValueOverlayMaterial(text);
            if (mat != null)
                text.fontSharedMaterial = mat;

            valueOverlayText = text;
        }

        valueOverlayText.transform.SetAsLastSibling();
        valuePhase = (GetInstanceID() & 0xff) * 0.37f;
    }

    /// <summary>
    /// 숫자 주변에 보랏빛 안개처럼 번지는 발광(언더레이)과 가는 외곽선을 가진 머티리얼을 만듭니다.
    /// </summary>
    private static Material GetValueOverlayMaterial(TMP_Text text)
    {
        if (valueOverlayMaterial != null)
            return valueOverlayMaterial;
        if (text.fontSharedMaterial == null)
            return null;

        Material mat = new Material(text.fontSharedMaterial) { name = "PlannedActionValue (Mystic Glow)" };
        if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
        {
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.12f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.18f, 0.06f, 0.35f, 0.9f));
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        }
        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.55f, 0.3f, 1f, 0.75f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.45f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.75f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        }

        valueOverlayMaterial = mat;
        return mat;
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
