using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보상 선택 화면에서 버튼 텍스트를 '물속 빛무리' 연출에 맞게 표시합니다.
///
/// 평소(detail = 0) : 버튼 배경을 숨기고 보상 이름만 간략히 보입니다. 글자가 물속처럼 일렁입니다.
/// 호버(detail = 1) : 이름이 위로 떠오르며 또렷해지고, 상세 설명이 빛무리 중심(비워진 자리)에 나타납니다.
///
/// RewardPopupFxController가 보상 모드에서 EnterPresentation()을 호출하고 매 프레임 SetState()로 값을 넘깁니다.
/// 상점 모드나 팝업 종료 시 ExitPresentation()으로 원래 레이아웃을 복원합니다.
/// </summary>
[DisallowMultipleComponent]
public class RewardSlotTextFx : MonoBehaviour
{
    [Header("Layout (보상 모드에서만 적용)")]
    [Tooltip("호버 판정 영역을 빛무리 크기에 맞게 넓힙니다.")]
    [SerializeField] private Vector2 presentationSize = new Vector2(320f, 400f);
    [SerializeField] private Vector2 titleSize = new Vector2(300f, 60f);
    [SerializeField] private float titleIdleY = 0f;
    [SerializeField] private float titleDetailY = 85f;
    [SerializeField] private float titleIdleFontSize = 30f;
    [SerializeField] private float titleDetailFontSize = 34f;
    [SerializeField] private Vector2 descriptionSize = new Vector2(250f, 170f);
    [SerializeField] private float descriptionStartY = -60f;
    [SerializeField] private float descriptionDetailY = -35f;
    [SerializeField] private float descriptionFontSize = 22f;

    [Header("Underwater Wave")]
    [SerializeField] private float waveAmplitude = 4.5f;
    [SerializeField] private float waveSpeed = 2.2f;
    [SerializeField] private float waveFrequency = 0.045f;
    [Tooltip("호버 상태에서도 남는 미세한 일렁임 비율입니다.")]
    [SerializeField, Range(0f, 1f)] private float detailWaveRemain = 0.12f;
    [SerializeField, Range(0f, 1f)] private float idleTitleAlpha = 0.85f;

    [Header("Text Look")]
    [SerializeField] private Color titleColor = Color.white;
    [SerializeField] private Color descriptionColor = new Color(0.94f, 0.96f, 1f, 1f);
    [Tooltip("글자 주변 빛 번짐 색(알파 = 세기)")]
    [SerializeField] private Color glowColor = new Color(1f, 1f, 1f, 0.45f);
    [SerializeField, Range(0f, 1f)] private float glowOuter = 0.35f;
    [SerializeField, Range(0f, 1f)] private float glowPower = 0.75f;
    [Tooltip("밝은 빛 위에서도 읽히도록 글자 뒤에 까는 옅은 그림자")]
    [SerializeField] private Color underlayColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField, Range(0f, 1f)] private float underlaySoftness = 0.6f;
    [SerializeField, Range(-1f, 1f)] private float underlayDilate = 0.15f;

    private RewardButtonUI buttonUI;
    private RectTransform rect;
    private Graphic background;
    private TMP_Text title;
    private TMP_Text description;

    private bool presenting;
    private float detail;
    private float visibility = 1f;
    private float phase;

    private struct TextState
    {
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;
        public Vector3 localScale;
        public TextAlignmentOptions alignment;
        public TextWrappingModes wrapping;
        public float fontSize;
        public bool autoSize;
        public float alpha;
        public Color color;
        public Material sharedMaterial;
    }

    private Material titleMaterial;
    private Material descriptionMaterial;

    private Vector2 savedSize;
    private Color savedBackgroundColor;
    private TextState savedTitle;
    private TextState savedDescription;

    public bool IsPresenting => presenting;

    /// <summary>
    /// 보상 모드 레이아웃으로 전환합니다. 원래 값은 저장해 두었다가 ExitPresentation에서 되돌립니다.
    /// </summary>
    public void EnterPresentation()
    {
        Resolve();
        if (presenting)
            return;

        presenting = true;
        detail = 0f;
        visibility = 0f;
        phase = Random.value * 10f;

        savedSize = rect.sizeDelta;
        rect.sizeDelta = presentationSize;

        if (background != null)
        {
            savedBackgroundColor = background.color;
            Color c = background.color;
            c.a = 0f;                    // 보이지 않지만 raycastTarget은 유지되어 호버 판정에 쓰입니다.
            background.color = c;
        }

        if (title != null)
        {
            savedTitle = Capture(title);
            Prepare(title, titleSize, TextAlignmentOptions.Center, TextWrappingModes.Normal, titleIdleFontSize);
            title.color = titleColor;
            titleMaterial = ApplyGlowMaterial(title, 1f);
        }

        if (description != null)
        {
            savedDescription = Capture(description);
            Prepare(description, descriptionSize, TextAlignmentOptions.Top, TextWrappingModes.Normal, descriptionFontSize);
            description.color = descriptionColor;
            descriptionMaterial = ApplyGlowMaterial(description, 0.6f);
        }

        Apply();
    }

    /// <summary>
    /// 원래 버튼 레이아웃으로 되돌립니다.
    /// </summary>
    public void ExitPresentation()
    {
        if (!presenting)
            return;

        presenting = false;
        rect.sizeDelta = savedSize;

        if (background != null)
            background.color = savedBackgroundColor;
        if (title != null)
            Restore(title, savedTitle);
        if (description != null)
            Restore(description, savedDescription);

        DestroyMaterial(ref titleMaterial);
        DestroyMaterial(ref descriptionMaterial);
    }

    /// <summary>
    /// 폰트 머티리얼 사본에 Glow(빛 번짐)와 Underlay(옅은 그림자)를 켭니다. SDF 폰트 셰이더에서만 동작합니다.
    /// </summary>
    private Material ApplyGlowMaterial(TMP_Text text, float strength)
    {
        Material source = text.fontSharedMaterial;
        if (source == null)
            return null;

        var material = new Material(source) { name = source.name + " (Reward Glow)", hideFlags = HideFlags.DontSave };

        bool hasGlow = material.HasProperty(ShaderUtilities.ID_GlowColor);
        if (hasGlow)
        {
            material.EnableKeyword(ShaderUtilities.Keyword_Glow);
            Color glow = glowColor;
            glow.a *= strength;
            material.SetColor(ShaderUtilities.ID_GlowColor, glow);
            material.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
            material.SetFloat(ShaderUtilities.ID_GlowInner, 0.05f);
            material.SetFloat(ShaderUtilities.ID_GlowOuter, glowOuter);
            material.SetFloat(ShaderUtilities.ID_GlowPower, glowPower);
        }

        if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);

            if (hasGlow)
            {
                // Glow가 빛 번짐을 담당하고, Underlay는 밝은 빛 위에서도 읽히도록 옅은 그림자로 씁니다.
                material.SetColor(ShaderUtilities.ID_UnderlayColor, underlayColor);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, underlayDilate);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, underlaySoftness);
            }
            else
            {
                // Mobile SDF 셰이더처럼 Glow가 없는 경우: Underlay를 흰 빛 번짐으로 대신 사용합니다.
                Color halo = glowColor;
                halo.a *= strength;
                material.SetColor(ShaderUtilities.ID_UnderlayColor, halo);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.9f);
            }
        }
        else if (!hasGlow)
        {
            Debug.LogWarning($"[RewardSlotTextFx] '{source.shader.name}' supports neither Glow nor Underlay; text glow is disabled. Use a TextMeshPro/Distance Field material.", text);
        }

        text.fontSharedMaterial = material;
        text.UpdateMeshPadding();
        return material;
    }

    private static void DestroyMaterial(ref Material material)
    {
        if (material == null)
            return;
        if (Application.isPlaying)
            Destroy(material);
        else
            DestroyImmediate(material);
        material = null;
    }

    /// <summary>
    /// detail: 0 = 간략(일렁임), 1 = 상세 표시. visibility: 등장/퇴장 페이드.
    /// </summary>
    public void SetState(float detail01, float visibility01)
    {
        detail = Mathf.Clamp01(detail01);
        visibility = Mathf.Clamp01(visibility01);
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
        float d = Smooth(detail);
        float time = Time.unscaledTime;

        if (title != null)
        {
            RectTransform t = title.rectTransform;
            // 평소에는 살짝 위아래로 떠다니고, 호버 시 위로 떠올라 고정됩니다.
            float drift = Mathf.Sin(time * 0.9f + phase) * 4f * (1f - d);
            t.anchoredPosition = new Vector2(0f, Mathf.Lerp(titleIdleY, titleDetailY, d) + drift);
            title.fontSize = Mathf.Lerp(titleIdleFontSize, titleDetailFontSize, d);

            float shimmer = 0.85f + 0.15f * Mathf.Sin(time * 1.7f + phase);
            title.alpha = visibility * Mathf.Lerp(idleTitleAlpha * shimmer, 1f, d);
            ApplyWave(title, waveAmplitude * Mathf.Lerp(1f, detailWaveRemain, d), 0f);
        }

        if (description != null)
        {
            RectTransform t = description.rectTransform;
            t.anchoredPosition = new Vector2(0f, Mathf.Lerp(descriptionStartY, descriptionDetailY, d));
            t.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, d);

            // 빛이 바깥으로 빠진 뒤에 글자가 떠오르도록 살짝 늦게 나타납니다.
            float appear = Smooth(Mathf.Clamp01((detail - 0.35f) / 0.65f));
            description.alpha = visibility * appear;
            ApplyWave(description, waveAmplitude * 0.7f * (1f - appear) + waveAmplitude * detailWaveRemain * 0.5f, 1.7f);
        }
    }

    /// <summary>
    /// 글자 정점을 사인파로 흔들어 물속에서 보는 듯한 굴절 일렁임을 만듭니다.
    /// </summary>
    private void ApplyWave(TMP_Text text, float amplitude, float phaseOffset)
    {
        text.ForceMeshUpdate();
        if (amplitude <= 0.01f || text.alpha <= 0.001f)
            return;

        TMP_TextInfo info = text.textInfo;
        float time = Time.unscaledTime * waveSpeed + phase + phaseOffset;

        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo character = info.characterInfo[i];
            if (!character.isVisible)
                continue;

            Vector3[] vertices = info.meshInfo[character.materialReferenceIndex].vertices;
            int vi = character.vertexIndex;
            Vector3 mid = (vertices[vi] + vertices[vi + 2]) * 0.5f;

            float w = time + mid.x * waveFrequency + mid.y * waveFrequency * 0.6f;
            Vector3 offset = new Vector3(Mathf.Sin(w * 0.7f) * amplitude * 0.35f, Mathf.Sin(w) * amplitude, 0f);

            for (int j = 0; j < 4; j++)
            {
                // 정점마다 위상을 조금씩 달리해 글자가 미세하게 휘어 보이게 합니다(굴절 느낌).
                float skew = Mathf.Sin(w * 1.3f + j * 1.57f) * amplitude * 0.18f;
                vertices[vi + j] += offset + new Vector3(skew, 0f, 0f);
            }
        }

        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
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
        }
        if (background == null)
            background = buttonUI != null && buttonUI.SelectButton != null && buttonUI.SelectButton.targetGraphic != null
                ? buttonUI.SelectButton.targetGraphic
                : GetComponent<Graphic>();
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
            fontSize = text.fontSize,
            autoSize = text.enableAutoSizing,
            alpha = text.alpha,
            color = text.color,
            sharedMaterial = text.fontSharedMaterial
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
        text.enableAutoSizing = state.autoSize;
        text.fontSize = state.fontSize;
        text.color = state.color;
        text.alpha = state.alpha;
        if (state.sharedMaterial != null)
        {
            text.fontSharedMaterial = state.sharedMaterial;
            text.UpdateMeshPadding();
        }
        text.ForceMeshUpdate();
    }

    private static float Smooth(float t) => t * t * (3f - 2f * t);
}
