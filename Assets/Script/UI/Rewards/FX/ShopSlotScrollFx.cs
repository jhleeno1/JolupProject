using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상점 화면에서 상품 버튼을 '두루마리'로 표시합니다.
///
/// 닫힘(open = 0) : 끈과 밀랍 봉인으로 묶인 말린 두루마리. 위에 상품 이름, 아래에 가격 꼬리표가 보입니다.
/// 열림(open = 1) : 봉인이 풀리며 위/아래 막대가 벌어지고, 가운데에서부터 양피지가 펼쳐져 설명과 가격이 잉크 글씨로 나타납니다.
///
/// RewardPopupFxController가 상점 모드에서 EnterPresentation()을 호출하고 매 프레임 SetState()로 값을 넘깁니다.
/// 보상 모드나 팝업 종료 시 ExitPresentation()으로 원래 버튼 모습을 복원합니다.
/// </summary>
[DisallowMultipleComponent]
public class ShopSlotScrollFx : MonoBehaviour
{
    [Header("Scroll Size")]
    [SerializeField] private float paperWidth = 300f;
    [SerializeField] private float paperOpenHeight = 380f;
    [SerializeField] private float rollWidth = 372f;
    [SerializeField] private float rollThickness = 46f;
    [Tooltip("닫혀 있을 때 마우스 판정 영역입니다. 열리면 펼쳐진 두루마리 전체로 넓어집니다.")]
    [SerializeField] private Vector2 closedHitSize = new Vector2(380f, 230f);

    [Header("Text Layout")]
    [SerializeField] private Vector2 titleSize = new Vector2(330f, 50f);
    [SerializeField] private float titleClosedGap = 18f;
    [SerializeField] private float titleOpenY = 140f;
    [SerializeField] private float titleClosedFontSize = 28f;
    [SerializeField] private float titleOpenFontSize = 30f;
    [SerializeField] private Vector2 descriptionSize = new Vector2(250f, 230f);
    [SerializeField] private float descriptionY = -25f;
    [SerializeField] private float descriptionFontSize = 22f;
    [SerializeField] private float costGap = 16f;
    [SerializeField] private float costFontSize = 24f;

    [Header("Colors")]
    [SerializeField] private Color titleClosedColor = new Color(1f, 0.88f, 0.62f, 1f);
    [SerializeField] private Color inkColor = new Color(0.25f, 0.14f, 0.06f, 1f);
    [SerializeField] private Color costColor = new Color(1f, 0.8f, 0.32f, 1f);
    [SerializeField] private Color paperTint = Color.white;
    [Tooltip("구매할 수 없는 상품의 두루마리 색입니다.")]
    [SerializeField] private Color unavailableTint = new Color(0.5f, 0.5f, 0.56f, 1f);
    [SerializeField] private Color sealColor = new Color(0.66f, 0.1f, 0.08f, 1f);
    [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.6f);

    [Header("Motion")]
    [Tooltip("닫힌 두루마리가 위아래로 떠다니는 폭입니다.")]
    [SerializeField] private float closedBobAmplitude = 4f;
    [SerializeField] private float closedBobSpeed = 1.6f;
    [Tooltip("등장할 때 위에서 내려오는 거리입니다.")]
    [SerializeField] private float appearDrop = 40f;

    [Header("Optional Sprites (비우면 코드로 생성)")]
    [SerializeField] private Sprite parchmentSprite;
    [SerializeField] private Sprite rollSprite;
    [SerializeField] private Sprite sealSprite;
    [SerializeField] private Sprite ribbonSprite;
    [SerializeField] private Sprite shadowSprite;

    private RewardButtonUI buttonUI;
    private RectTransform rect;
    private Graphic background;
    private TMP_Text title;
    private TMP_Text description;
    private Image icon;

    private RectTransform root;
    private Image shadow;
    private RectTransform paperMask;
    private Image paper;
    private Image rollTop;
    private Image rollBottom;
    private Image ribbon;
    private Image seal;
    private TextMeshProUGUI costText;
    private int shownCost = int.MinValue;

    private bool presenting;
    private float open;
    private float visibility = 1f;
    private float availability = 1f;
    private float phase;

    private struct TextState
    {
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;
        public Vector3 localScale;
        public TextAlignmentOptions alignment;
        public TextWrappingModes wrapping;
        public FontStyles fontStyle;
        public float fontSize;
        public bool autoSize;
        public float alpha;
        public Color color;
    }

    private Vector2 savedSize;
    private Vector2 savedPivot;
    private Vector2 savedAnchoredPosition;
    private Color savedBackgroundColor;
    private bool savedIconEnabled;
    private TextState savedTitle;
    private TextState savedDescription;

    public bool IsPresenting => presenting;

    /// <summary>
    /// 두루마리 모습으로 전환합니다. 원래 값은 저장해 두었다가 ExitPresentation에서 되돌립니다.
    /// </summary>
    public void EnterPresentation()
    {
        Resolve();
        if (presenting)
            return;

        presenting = true;
        open = 0f;
        visibility = 0f;
        availability = 1f;
        phase = Random.value * 10f;
        shownCost = int.MinValue;

        // 크기를 바꿔도 중심이 움직이지 않도록 피벗을 가운데로 옮깁니다.
        savedSize = rect.sizeDelta;
        savedPivot = rect.pivot;
        savedAnchoredPosition = rect.anchoredPosition;
        Vector2 pivotShift = new Vector2(0.5f, 0.5f) - rect.pivot;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition += Vector2.Scale(pivotShift, Vector2.Scale(rect.rect.size, (Vector2)rect.localScale));

        if (background != null)
        {
            savedBackgroundColor = background.color;
            Color c = background.color;
            c.a = 0f;                    // 보이지 않지만 raycastTarget은 유지되어 호버/클릭 판정에 쓰입니다.
            background.color = c;
        }

        if (icon != null)
        {
            savedIconEnabled = icon.enabled;
            icon.enabled = false;
        }

        BuildVisuals();
        root.gameObject.SetActive(true);

        if (title != null)
        {
            savedTitle = Capture(title);
            Prepare(title, titleSize, TextAlignmentOptions.Center, TextWrappingModes.NoWrap, titleClosedFontSize);
            title.enableAutoSizing = true;
            title.fontSizeMin = 16f;
            title.fontStyle = FontStyles.Bold;
        }

        if (description != null)
        {
            savedDescription = Capture(description);
            Prepare(description, descriptionSize, TextAlignmentOptions.Top, TextWrappingModes.Normal, descriptionFontSize);
            description.color = inkColor;
        }

        Apply();
    }

    /// <summary>
    /// 원래 버튼 모습으로 되돌립니다.
    /// </summary>
    public void ExitPresentation()
    {
        if (!presenting)
            return;

        presenting = false;
        rect.sizeDelta = savedSize;
        rect.pivot = savedPivot;
        rect.anchoredPosition = savedAnchoredPosition;

        if (background != null)
            background.color = savedBackgroundColor;
        if (icon != null)
            icon.enabled = savedIconEnabled;
        if (title != null)
            Restore(title, savedTitle);
        if (description != null)
            Restore(description, savedDescription);
        if (root != null)
            root.gameObject.SetActive(false);
    }

    /// <summary>
    /// open: 0 = 말린 상태, 1 = 펼친 상태. visibility: 등장/퇴장. availability: 0 = 구매 불가(회색), 1 = 구매 가능.
    /// </summary>
    public void SetState(float open01, float visibility01, float availability01)
    {
        open = Mathf.Clamp01(open01);
        visibility = Mathf.Clamp01(visibility01);
        availability = Mathf.Clamp01(availability01);
    }

    private void LateUpdate()
    {
        if (presenting)
            Apply();
    }

    private void OnDisable()
    {
        ExitPresentation();
    }

    private void Apply()
    {
        float o = Smooth(open);
        float vis = Smooth(visibility);
        float time = Time.unscaledTime;

        // 판정 영역: 닫히면 작게, 펼쳐지면 두루마리 전체
        Vector2 openHitSize = new Vector2(Mathf.Max(rollWidth, closedHitSize.x), paperOpenHeight + rollThickness * 2f);
        rect.sizeDelta = Vector2.Lerp(closedHitSize, openHitSize, o);

        // 등장: 위에서 살짝 내려오며 나타남. 닫혀 있는 동안은 천천히 떠다님.
        float bob = Mathf.Sin(time * closedBobSpeed + phase) * closedBobAmplitude * (1f - o);
        root.anchoredPosition = new Vector2(0f, bob + (1f - vis) * appearDrop);
        root.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, vis);

        float paperHeight = paperOpenHeight * o;
        // 닫혀 있을 때 두 막대가 겹쳐 굵은 말린 두루마리 하나처럼 보입니다.
        float rollOffset = paperHeight * 0.5f + rollThickness * 0.3f;

        Color tint = Color.Lerp(unavailableTint, paperTint, availability);

        SetRect(shadow.rectTransform, new Vector2(0f, -6f),
            new Vector2(rollWidth * 1.25f, (rollOffset * 2f + rollThickness) * 1.35f + 40f));
        shadow.color = WithAlpha(shadowColor, shadowColor.a * vis);

        SetRect(paperMask, Vector2.zero, new Vector2(paperWidth, rollOffset * 2f));
        SetRect(paper.rectTransform, Vector2.zero, new Vector2(paperWidth, paperOpenHeight + rollThickness * 0.6f));
        paper.color = WithAlpha(tint, vis);
        paper.enabled = rollOffset > rollThickness * 0.31f;

        SetRect(rollTop.rectTransform, new Vector2(0f, rollOffset), new Vector2(rollWidth, rollThickness));
        SetRect(rollBottom.rectTransform, new Vector2(0f, -rollOffset), new Vector2(rollWidth, rollThickness));
        rollTop.color = WithAlpha(tint, vis);
        rollBottom.color = WithAlpha(tint * 0.92f, vis);

        // 끈과 봉인: 열리기 시작하면 바로 풀려 사라집니다.
        float untie = Smooth(Mathf.Clamp01(open * 3f));
        Color sealTint = Color.Lerp(new Color(0.4f, 0.4f, 0.44f, 1f), sealColor, availability);
        SetRect(ribbon.rectTransform, Vector2.zero, new Vector2(22f, (rollOffset * 2f + rollThickness) * 1.08f));
        ribbon.color = WithAlpha(sealTint * 0.85f, vis * (1f - untie));
        float sealSize = 62f * (1f + untie * 0.35f);
        SetRect(seal.rectTransform, new Vector2(0f, -untie * 18f), new Vector2(sealSize, sealSize));
        seal.color = WithAlpha(sealTint, vis * (1f - untie));

        float rollTopEdge = rollOffset + rollThickness * 0.5f;

        if (title != null)
        {
            float closedY = rollTopEdge + titleClosedGap + titleSize.y * 0.5f;
            title.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(closedY, titleOpenY, o) + root.anchoredPosition.y);
            title.fontSize = Mathf.Lerp(titleClosedFontSize, titleOpenFontSize, o);
            title.fontSizeMax = title.fontSize;
            Color closedColor = Color.Lerp(titleClosedColor * 0.6f, titleClosedColor, availability);
            title.color = WithAlpha(Color.Lerp(closedColor, inkColor, o), vis);
        }

        if (description != null)
        {
            // 양피지가 충분히 펼쳐진 뒤에 글자가 번지듯 나타납니다.
            float appear = Smooth(Mathf.Clamp01((open - 0.55f) / 0.45f));
            description.rectTransform.anchoredPosition = new Vector2(0f, descriptionY + root.anchoredPosition.y);
            description.color = WithAlpha(inkColor, vis * appear);
        }

        UpdateCost(vis, o, rollOffset);
    }

    private void UpdateCost(float vis, float o, float rollOffset)
    {
        if (costText == null)
            return;

        ShopOfferData offer = buttonUI != null ? buttonUI.CurrentShopOffer : null;
        int cost = offer != null ? offer.BaseCost : -1;
        if (cost != shownCost)
        {
            shownCost = cost;
            costText.text = cost >= 0 ? $"{cost} G" : string.Empty;
        }

        // 가격 꼬리표는 닫혀 있을 때만 보이고, 펼치면 설명 속 가격으로 대신합니다.
        float hide = Smooth(Mathf.Clamp01(o * 2.5f));
        float y = -(rollOffset + rollThickness * 0.5f + costGap + costFontSize * 0.5f);
        SetRect(costText.rectTransform, new Vector2(0f, y), new Vector2(200f, costFontSize * 1.4f));
        costText.fontSize = costFontSize;
        Color c = Color.Lerp(costColor * 0.55f, costColor, availability);
        costText.color = WithAlpha(c, vis * (1f - hide));
    }

    private void BuildVisuals()
    {
        if (root != null)
            return;

        root = NewRect("[Scroll]", rect);
        root.SetSiblingIndex(0);   // 버튼의 글자보다 뒤에 그립니다.

        shadow = NewImage("Shadow", root, shadowSprite != null ? shadowSprite : RewardFxTextures.RadialGlow);

        paperMask = NewRect("Paper Mask", root);
        paperMask.gameObject.AddComponent<RectMask2D>();
        paper = NewImage("Paper", paperMask, parchmentSprite != null ? parchmentSprite : ShopScrollTextures.Parchment);

        rollBottom = NewImage("Roll Bottom", root, rollSprite != null ? rollSprite : ShopScrollTextures.Roll);
        rollTop = NewImage("Roll Top", root, rollSprite != null ? rollSprite : ShopScrollTextures.Roll);
        ribbon = NewImage("Ribbon", root, ribbonSprite != null ? ribbonSprite : ShopScrollTextures.Ribbon);
        seal = NewImage("Seal", root, sealSprite != null ? sealSprite : ShopScrollTextures.Seal);

        var costGo = new GameObject("Cost Tag", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        costGo.layer = gameObject.layer;
        costGo.transform.SetParent(root, false);
        costText = costGo.GetComponent<TextMeshProUGUI>();
        if (title != null)
        {
            costText.font = title.font;
            costText.fontSharedMaterial = title.fontSharedMaterial;
        }
        costText.alignment = TextAlignmentOptions.Center;
        costText.textWrappingMode = TextWrappingModes.NoWrap;
        costText.fontStyle = FontStyles.Bold;
        costText.raycastTarget = false;
        RectTransform costRect = costText.rectTransform;
        costRect.anchorMin = costRect.anchorMax = new Vector2(0.5f, 0.5f);
        costRect.pivot = new Vector2(0.5f, 0.5f);
    }

    private RectTransform NewRect(string objectName, RectTransform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = Vector2.zero;
        return r;
    }

    private Image NewImage(string objectName, RectTransform parent, Sprite sprite)
    {
        RectTransform r = NewRect(objectName, parent);
        r.gameObject.AddComponent<CanvasRenderer>();
        Image image = r.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, 0f);
        return image;
    }

    private void Resolve()
    {
        if (rect == null)
            rect = (RectTransform)transform;
        if (buttonUI == null)
            buttonUI = GetComponent<RewardButtonUI>();
        if (buttonUI != null)
        {
            title = buttonUI.TitleText;
            description = buttonUI.DescriptionText;
            icon = buttonUI.IconImage;
        }
        if (background == null)
            background = buttonUI != null && buttonUI.SelectButton != null && buttonUI.SelectButton.targetGraphic != null
                ? buttonUI.SelectButton.targetGraphic
                : GetComponent<Graphic>();
    }

    private static void SetRect(RectTransform r, Vector2 position, Vector2 size)
    {
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    private static Color WithAlpha(Color c, float alpha)
    {
        c.a = Mathf.Clamp01(alpha);
        return c;
    }

    private static TextState Capture(TMP_Text text)
    {
        RectTransform t = text.rectTransform;
        return new TextState
        {
            anchorMin = t.anchorMin,
            anchorMax = t.anchorMax,
            pivot = t.pivot,
            anchoredPosition = t.anchoredPosition,
            sizeDelta = t.sizeDelta,
            localScale = t.localScale,
            alignment = text.alignment,
            wrapping = text.textWrappingMode,
            fontStyle = text.fontStyle,
            fontSize = text.fontSize,
            autoSize = text.enableAutoSizing,
            alpha = text.alpha,
            color = text.color
        };
    }

    private static void Prepare(TMP_Text text, Vector2 size, TextAlignmentOptions alignment, TextWrappingModes wrapping, float fontSize)
    {
        RectTransform t = text.rectTransform;
        t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
        t.pivot = new Vector2(0.5f, 0.5f);
        t.sizeDelta = size;
        t.localScale = Vector3.one;
        text.alignment = alignment;
        text.textWrappingMode = wrapping;
        text.enableAutoSizing = false;
        text.fontSize = fontSize;
    }

    private static void Restore(TMP_Text text, TextState state)
    {
        RectTransform t = text.rectTransform;
        t.anchorMin = state.anchorMin;
        t.anchorMax = state.anchorMax;
        t.pivot = state.pivot;
        t.anchoredPosition = state.anchoredPosition;
        t.sizeDelta = state.sizeDelta;
        t.localScale = state.localScale;
        text.alignment = state.alignment;
        text.textWrappingMode = state.wrapping;
        text.fontStyle = state.fontStyle;
        text.enableAutoSizing = state.autoSize;
        text.fontSize = state.fontSize;
        text.color = state.color;
        text.alpha = state.alpha;
        text.ForceMeshUpdate();
    }

    private static float Smooth(float t) => t * t * (3f - 2f * t);
}
