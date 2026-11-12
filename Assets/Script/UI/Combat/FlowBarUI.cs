using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 최상단의 '흐름 바'입니다.
///
/// - 모양: 가운데를 기준으로 양쪽으로 뻗은 막대(세키로 체간)에, 가는 금빛 테두리와
///         잃은 만큼 늦게 따라 줄어드는 붉은 잔상(몬스터 헌터 와일즈 체력바)을 더했습니다.
/// - 표시: 이번 턴에 공격하는 쪽의 흐름입니다. 흐름이 줄면 양 끝이 가운데로 깎여 들어오고,
///         낮아지면 붉게 달아오르며 맥박치듯 깜박입니다. 0이 되면 '흐름 붕괴'가 터집니다.
/// - 예상: 스케줄표의 행동에 마우스를 올리면 그 순서의 합까지 진행했을 때의 흐름을 미리 보여 줍니다.
///         깎일 부분이 깜박이고, 합마다 눈금이 찍히며, 도중에 붕괴하면 그 지점을 알려 줍니다.
///
/// 프리팹 없이 코드로 만들어지며, 전투 UI 캔버스 맨 위에 붙습니다.
/// </summary>
public class FlowBarUI : MonoBehaviour
{
    public static FlowBarUI Instance { get; private set; }

    [Header("크기")]
    [SerializeField] private float barWidth = 760f;
    [SerializeField] private float barHeight = 14f;
    [SerializeField] private float topMargin = 6f;

    [Header("색")]
    [SerializeField] private Color playerFill = new Color(1f, 0.93f, 0.72f, 1f);
    [SerializeField] private Color enemyFill = new Color(1f, 0.55f, 0.45f, 1f);
    [SerializeField] private Color dangerFill = new Color(1f, 0.32f, 0.12f, 1f);
    [SerializeField] private Color trailColor = new Color(0.85f, 0.12f, 0.1f, 0.9f);
    [SerializeField] private Color previewColor = new Color(0.72f, 0.5f, 1f, 1f);
    [SerializeField] private Color frameColor = new Color(0.86f, 0.72f, 0.42f, 1f);
    [SerializeField, Range(0f, 1f)] private float dangerRatio = 0.35f;

    // 흐름 상태
    private Unit attacker;
    private Unit defender;
    private int maxFlow = 100;
    private float shownFlow = 100f;     // 화면에 보이는 값(부드럽게 따라감)
    private float targetFlow = 100f;    // 실제 값
    private float trailFlow = 100f;     // 붉은 잔상
    private float trailHold;            // 잔상이 줄어들기 전 멈춰 있는 시간
    private float breakFlash;           // 붕괴 연출 진행도
    private bool isPlayingVisuals;

    // 미리보기
    private bool hasPreview;
    private int previewFlow;
    private readonly List<int> previewSteps = new List<int>();
    private int previewBreakIndex = -1;
    private int previewIndex = -1;

    // UI 요소
    private RectTransform root;
    private RectTransform barArea;
    private Image trailImage;
    private Image previewImage;
    private Image fillImage;
    private Image fillGlowImage;
    private Image emblemImage;
    private Image emblemInner;
    private TMP_Text titleText;
    private TMP_Text valueText;
    private TMP_Text previewText;
    private CanvasGroup canvasGroup;
    private readonly List<RectTransform> ticks = new List<RectTransform>();

    private BattleVisualManager boundVisualManager;
    private const float BarY = 30f;   // 제목 아래 막대 중심 높이
    private static Sprite softSprite;
    private static TMP_FontAsset koreanFont;
    private static Sprite glowSprite;

    // ------------------------------------------------------------------ 생성

    /// <summary>
    /// 체력·피로도 같은 다른 상태 UI와 같은 부모(상단 정보 영역)에 흐름 바를 하나 만들고 돌려줍니다.
    /// 상태 UI와 같은 층에 있으므로 보상·상점 같은 다른 화면이 위에 뜨면 함께 가려집니다.
    /// </summary>
    public static FlowBarUI Ensure(Transform statRoot)
    {
        if (statRoot == null)
            return Instance;

        if (Instance != null)
        {
            if (Instance.transform.parent != statRoot)
                Instance.transform.SetParent(statRoot, false);
            return Instance;
        }

        GameObject go = new GameObject("[UI] Flow Bar", typeof(RectTransform));
        go.layer = statRoot.gameObject.layer;
        go.transform.SetParent(statRoot, false);
        FlowBarUI bar = go.AddComponent<FlowBarUI>();
        bar.Build();
        return bar;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        UnbindVisualManager();
    }

    private void Build()
    {
        // 기본 TMP 폰트에는 한글이 없으므로, 캔버스 안에서 한글을 그릴 수 있는 폰트를 찾아 씁니다.
        foreach (TMP_Text existing in transform.root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (existing != null && existing.font != null && existing.font.HasCharacter('흐', true, true))
            {
                koreanFont = existing.font;
                break;
            }
        }

        root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -topMargin);
        root.sizeDelta = new Vector2(barWidth + 80f, BarY + barHeight + 30f);
        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;

        // 막대 영역 (가운데 기준)
        barArea = NewRect("Bar", root, new Vector2(0.5f, 1f), new Vector2(0f, -BarY), new Vector2(barWidth, barHeight));

        // 바깥 그림자 + 금빛 테두리 (몬헌 와일즈 느낌의 가는 장식선)
        NewImage("Shadow", barArea, Vector2.zero, new Vector2(barWidth + 26f, barHeight + 20f), GlowSprite, new Color(0f, 0f, 0f, 0.55f));
        NewImage("Frame", barArea, Vector2.zero, new Vector2(barWidth + 6f, barHeight + 6f), null, frameColor);
        NewImage("Back", barArea, Vector2.zero, new Vector2(barWidth + 2f, barHeight + 2f), null, new Color(0.05f, 0.04f, 0.06f, 0.92f));
        NewImage("Groove", barArea, Vector2.zero, new Vector2(barWidth, barHeight * 0.35f), null, new Color(1f, 1f, 1f, 0.04f));

        trailImage = NewImage("Trail", barArea, Vector2.zero, new Vector2(barWidth, barHeight), null, trailColor);
        previewImage = NewImage("Preview", barArea, Vector2.zero, new Vector2(barWidth, barHeight), null, previewColor);
        fillGlowImage = NewImage("FillGlow", barArea, Vector2.zero, new Vector2(barWidth + 24f, barHeight + 22f), GlowSprite, new Color(1f, 0.8f, 0.4f, 0.35f));
        fillImage = NewImage("Fill", barArea, Vector2.zero, new Vector2(barWidth, barHeight), SoftSprite, playerFill);

        // 양 끝 장식 (작은 마름모)
        foreach (float side in new[] { -1f, 1f })
        {
            Image cap = NewImage(side < 0 ? "CapL" : "CapR", barArea, new Vector2(side * (barWidth * 0.5f + 10f), 0f), new Vector2(9f, 9f), null, frameColor);
            cap.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image line = NewImage(side < 0 ? "WingL" : "WingR", barArea, new Vector2(side * (barWidth * 0.5f + 26f), 0f), new Vector2(22f, 1.5f), null, frameColor);
            line.color = new Color(frameColor.r, frameColor.g, frameColor.b, 0.7f);
        }

        // 가운데 문장 (세키로 체간의 중심점)
        emblemImage = NewImage("Emblem", barArea, Vector2.zero, new Vector2(30f, 30f), null, frameColor);
        emblemImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        emblemInner = NewImage("EmblemInner", emblemImage.rectTransform, Vector2.zero, new Vector2(23f, 23f), null, new Color(0.08f, 0.05f, 0.1f, 1f));

        titleText = NewText("Title", root, new Vector2(0f, -2f), new Vector2(300f, 16f), 13f, FontStyles.Bold);
        titleText.characterSpacing = 8f;
        valueText = NewText("Value", barArea, new Vector2(0f, 0f), new Vector2(60f, 20f), 12f, FontStyles.Bold);
        previewText = NewText("Preview", root, new Vector2(0f, -(BarY + barHeight * 0.5f + 10f)), new Vector2(barWidth, 18f), 13f, FontStyles.Italic);
        previewText.color = new Color(0.86f, 0.78f, 1f, 1f);

        SetPreviewVisible(false);
    }

    // ------------------------------------------------------------------ 외부 연결

    /// <summary>
    /// 스케줄표가 갱신될 때 호출됩니다. 이번 턴의 공격자와 방어자를 알려 줍니다.
    /// </summary>
    public void SetContext(Unit playerUnit, Unit enemyUnit, bool isPlayerAttackTurn)
    {
        attacker = isPlayerAttackTurn ? playerUnit : enemyUnit;
        defender = isPlayerAttackTurn ? enemyUnit : playerUnit;
        if (attacker == null)
            return;

        BindVisualManager();

        maxFlow = Mathf.Max(1, GetStartingFlow(attacker));
        if (!isPlayingVisuals)
        {
            int flow = attacker.currentFlow > 0 ? attacker.currentFlow : maxFlow;
            targetFlow = shownFlow = trailFlow = flow;
        }

        bool isPlayer = attacker.unitType == Unit.UnitType.Ally;
        titleText.text = isPlayer ? "나의 흐름" : "적의 흐름";
        canvasGroup.alpha = 1f;
        ClearPreview();
    }

    /// <summary>
    /// 전투 UI가 정리될 때 바를 숨깁니다.
    /// </summary>
    public void Hide()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
        ClearPreview();
    }

    /// <summary>
    /// 스케줄표 버튼에 마우스를 올렸을 때, 그 순서의 합까지 진행한 흐름을 예측해 보여 줍니다.
    /// </summary>
    public void PreviewUntil(int scheduleIndex)
    {
        if (attacker == null || isPlayingVisuals || scheduleIndex < 0)
            return;

        FlowRule rule = GetFlowRule();
        if (rule == null)
            return;

        previewSteps.Clear();
        previewBreakIndex = -1;
        previewIndex = scheduleIndex;

        int flow = Mathf.RoundToInt(targetFlow);
        List<ActionInstance> attacks = attacker.plannedAttackActions;
        List<ActionInstance> defenses = defender != null ? defender.plannedDefenseActions : null;
        int last = Mathf.Min(scheduleIndex, attacks.Count - 1);

        for (int i = 0; i <= last; i++)
        {
            int atk = attacks[i] != null ? attacks[i].currentValue : 0;
            int def = (defenses != null && i < defenses.Count && defenses[i] != null) ? defenses[i].currentValue : 0;
            flow -= rule.CalculateFlowLoss(atk, def);
            previewSteps.Add(flow);
            if (flow <= 0)
            {
                previewBreakIndex = i;
                break;
            }
        }

        previewFlow = Mathf.Max(0, flow);
        hasPreview = true;
        UpdatePreviewText(scheduleIndex, attacks.Count);
        SetPreviewVisible(true);
    }

    public void ClearPreview()
    {
        hasPreview = false;
        previewSteps.Clear();
        SetPreviewVisible(false);
    }

    private void UpdatePreviewText(int scheduleIndex, int attackCount)
    {
        int start = Mathf.RoundToInt(targetFlow);
        string arrow = $"{start} → <b>{previewFlow}</b>";
        if (scheduleIndex >= attackCount)
        {
            previewText.text = $"이 순서에는 공격이 없습니다  ·  예상 흐름 {arrow}";
            return;
        }

        if (previewBreakIndex >= 0)
        {
            int remaining = attackCount - previewBreakIndex - 1;
            string cut = remaining > 0 ? $"  ·  남은 공격 {remaining}개 중단" : "";
            previewText.text = $"<color=#FF6A4D>흐름 붕괴</color>  ·  {previewBreakIndex + 1}번째 합에서 흐름이 바닥남{cut}";
            return;
        }

        int lastLoss = previewSteps.Count >= 2 ? previewSteps[previewSteps.Count - 2] - previewSteps[previewSteps.Count - 1]
            : start - previewFlow;
        string step = lastLoss > 0 ? $"  ·  {scheduleIndex + 1}번째 합 −{lastLoss}" : $"  ·  {scheduleIndex + 1}번째 합 손실 없음";
        previewText.text = $"예상 흐름 {arrow}{step}";
    }

    // ------------------------------------------------------------------ 전투 연출 연동

    private void BindVisualManager()
    {
        BattleVisualManager vm = BattleManager.Instance != null ? BattleManager.Instance.VisualManager : null;
        if (vm == null || vm == boundVisualManager)
            return;

        UnbindVisualManager();
        boundVisualManager = vm;
        vm.OnVisualsStarted += HandleVisualsStarted;
        vm.OnVisualStatusUpdate += HandleVisualStatusUpdate;
        vm.OnVisualsEnded += HandleVisualsEnded;
    }

    private void UnbindVisualManager()
    {
        if (boundVisualManager == null)
            return;
        boundVisualManager.OnVisualsStarted -= HandleVisualsStarted;
        boundVisualManager.OnVisualStatusUpdate -= HandleVisualStatusUpdate;
        boundVisualManager.OnVisualsEnded -= HandleVisualsEnded;
        boundVisualManager = null;
    }

    private void HandleVisualsStarted()
    {
        isPlayingVisuals = true;
        ClearPreview();
        targetFlow = shownFlow = trailFlow = maxFlow;
    }

    private void HandleVisualStatusUpdate(VisualEvent evt)
    {
        if (evt == null)
            return;

        // 스냅샷의 source 는 항상 이번 턴의 공격자입니다.
        float newFlow = Mathf.Max(0, evt.sourceFlow);
        if (newFlow < targetFlow)
            trailHold = 0.45f;
        targetFlow = newFlow;

        if (evt.type == VisualEventType.FlowDepleted)
            breakFlash = 1f;
    }

    private void HandleVisualsEnded()
    {
        isPlayingVisuals = false;
    }

    // ------------------------------------------------------------------ 갱신

    private void Update()
    {
        if (fillImage == null || canvasGroup.alpha <= 0f)
            return;

        float dt = Time.unscaledDeltaTime;
        shownFlow = Mathf.MoveTowards(shownFlow, targetFlow, Mathf.Max(60f, Mathf.Abs(targetFlow - shownFlow) * 10f) * dt);
        if (trailHold > 0f)
            trailHold -= dt;
        else
            trailFlow = Mathf.MoveTowards(trailFlow, shownFlow, 45f * dt);
        if (trailFlow < shownFlow)
            trailFlow = shownFlow;

        float ratio = Mathf.Clamp01(shownFlow / maxFlow);
        float displayRatio = hasPreview ? Mathf.Clamp01(previewFlow / (float)maxFlow) : ratio;

        SetWidth(fillImage, displayRatio);
        SetWidth(fillGlowImage, displayRatio, 24f);
        SetWidth(trailImage, Mathf.Clamp01(trailFlow / maxFlow));
        SetWidth(previewImage, ratio);

        bool isPlayer = attacker == null || attacker.unitType == Unit.UnitType.Ally;
        Color baseColor = isPlayer ? playerFill : enemyFill;
        float danger = Mathf.InverseLerp(dangerRatio, dangerRatio * 0.4f, displayRatio);
        float t = Time.unscaledTime;
        float pulse = danger > 0f ? 0.5f + 0.5f * Mathf.Sin(t * 9f) : 0f;
        Color fill = Color.Lerp(baseColor, dangerFill, Mathf.Clamp01(danger + 0.25f * pulse * danger));
        fillImage.color = fill;
        fillGlowImage.color = new Color(fill.r, fill.g * 0.8f, fill.b * 0.6f, 0.25f + 0.35f * danger + 0.2f * pulse * danger);

        // 예상 손실 부분은 보랏빛으로 깜박임
        if (hasPreview)
        {
            float blink = 0.45f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 7f));
            previewImage.color = new Color(previewColor.r, previewColor.g, previewColor.b, blink);
        }

        // 붕괴 연출: 문장과 테두리가 붉게 번쩍이고 바가 살짝 흔들림
        if (breakFlash > 0f)
        {
            breakFlash = Mathf.Max(0f, breakFlash - dt * 1.4f);
            float shake = breakFlash * 6f;
            barArea.anchoredPosition = new Vector2(Random.Range(-shake, shake), -BarY + Random.Range(-shake, shake) * 0.5f);
            emblemImage.color = Color.Lerp(frameColor, new Color(1f, 0.25f, 0.1f, 1f), breakFlash);
            emblemImage.rectTransform.localScale = Vector3.one * (1f + breakFlash * 0.6f);
        }
        else
        {
            barArea.anchoredPosition = new Vector2(0f, -BarY);
            emblemImage.color = Color.Lerp(frameColor, dangerFill, danger * (0.5f + 0.5f * pulse));
            emblemImage.rectTransform.localScale = Vector3.one;
        }

        int shownNumber = hasPreview ? previewFlow : Mathf.RoundToInt(shownFlow);
        valueText.text = shownNumber.ToString();
        valueText.color = hasPreview ? new Color(0.85f, 0.75f, 1f, 1f) : (danger > 0f ? new Color(1f, 0.7f, 0.6f, 1f) : new Color(1f, 0.95f, 0.85f, 1f));
        titleText.color = new Color(frameColor.r, frameColor.g, frameColor.b, 0.95f);

        UpdateTicks();
    }

    private void UpdateTicks()
    {
        int needed = hasPreview ? previewSteps.Count * 2 : 0;
        while (ticks.Count < needed)
        {
            Image tick = NewImage("Tick", barArea, Vector2.zero, new Vector2(2f, barHeight + 8f), null, Color.white);
            ticks.Add(tick.rectTransform);
        }

        for (int i = 0; i < ticks.Count; i++)
        {
            bool on = i < needed;
            if (ticks[i].gameObject.activeSelf != on)
                ticks[i].gameObject.SetActive(on);
            if (!on)
                continue;

            int step = i / 2;
            float side = (i % 2 == 0) ? -1f : 1f;
            float r = Mathf.Clamp01(Mathf.Max(0, previewSteps[step]) / (float)maxFlow);
            ticks[i].anchoredPosition = new Vector2(side * barWidth * 0.5f * r, 0f);
            bool isBreak = step == previewBreakIndex;
            ticks[i].GetComponent<Image>().color = isBreak ? new Color(1f, 0.35f, 0.2f, 1f) : new Color(1f, 1f, 1f, 0.85f);
        }
    }

    private void SetPreviewVisible(bool visible)
    {
        if (previewImage != null)
            previewImage.enabled = visible;
        if (previewText != null)
            previewText.enabled = visible;
    }

    private void SetWidth(Image image, float ratio, float extra = 0f)
    {
        image.rectTransform.sizeDelta = new Vector2(barWidth * ratio + (ratio > 0f ? extra : 0f), image.rectTransform.sizeDelta.y);
    }

    // ------------------------------------------------------------------ 규칙

    private static FlowRule GetFlowRule()
    {
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        return rules != null ? rules.FlowRule : null;
    }

    private static int GetStartingFlow(Unit unit)
    {
        CombatRuleSet rules = BattleManager.Instance != null ? BattleManager.Instance.Rules : CombatRuleSet.Default;
        return rules != null && rules.TurnResourceRule != null ? rules.TurnResourceRule.GetStartingFlow(unit) : 100;
    }

    // ------------------------------------------------------------------ UI 도우미

    private static RectTransform NewRect(string name, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static Image NewImage(string name, RectTransform parent, Vector2 pos, Vector2 size, Sprite sprite, Color color)
    {
        RectTransform rt = NewRect(name, parent, new Vector2(0.5f, 0.5f), pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text NewText(string name, RectTransform parent, Vector2 pos, Vector2 size, float fontSize, FontStyles style)
    {
        RectTransform rt = NewRect(name, parent, new Vector2(0.5f, parent.name == "Bar" ? 0.5f : 1f), pos, size);
        rt.pivot = new Vector2(0.5f, parent.name == "Bar" ? 0.5f : 1f);
        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (koreanFont != null)
            text.font = koreanFont;
        else if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.richText = true;
        return text;
    }

    /// <summary>위아래가 살짝 어두운 막대용 스프라이트(입체감).</summary>
    private static Sprite SoftSprite
    {
        get
        {
            if (softSprite != null)
                return softSprite;
            const int h = 16;
            Texture2D tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float shade = Mathf.Lerp(0.72f, 1f, Mathf.Sin(v * Mathf.PI)) + (v > 0.6f && v < 0.8f ? 0.08f : 0f);
                tex.SetPixel(0, y, new Color(shade, shade, shade, 1f));
            }
            tex.Apply();
            softSprite = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f));
            return softSprite;
        }
    }

    /// <summary>가장자리로 부드럽게 사라지는 발광/그림자용 스프라이트.</summary>
    private static Sprite GlowSprite
    {
        get
        {
            if (glowSprite != null)
                return glowSprite;
            const int w = 64, h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                    float dy = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                    float a = Mathf.Clamp01(1f - Mathf.Max(Mathf.Pow(dx, 6f), dy));
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            glowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(20, 10, 20, 10));
            return glowSprite;
        }
    }
}
