using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;

/// <summary>
/// 보상 선택 / 상점 팝업의 배경 연출을 담당합니다.
///
/// 보상 선택: 화면이 암전되고, 각 보상 위치에 서로 다른 색의 빛무리 3개가 일렁입니다.
/// 상점    : 화면이 암전되고, 화면 아래 중앙에서 각 상품으로 빛의 길이 뻗어 비춥니다.
///
/// 렌더링 순서 (같은 캔버스 sortingLayer 안에서)
///   [부모 캔버스 order]      암전 이미지 + 빛무리/빛길 UI 이미지 (Back 레이어)
///   [order + vfxOffset]      VFX Graph 입자 (VFX 레이어)
///   [order + foreground]     기존 버튼/텍스트 (런타임에 override sorting 캔버스 부여)
/// </summary>
[DisallowMultipleComponent]
public class RewardPopupFxController : MonoBehaviour
{
    private enum FxMode
    {
        None,
        Reward,
        Shop
    }

    private const string BackLayerName = "[FX] Back Layer";
    private const string VfxLayerName = "[FX] VFX Layer";

    [Header("Background")]
    [Tooltip("암전에 사용할 전체 화면 이미지입니다. 비워두면 이 오브젝트의 Image를 사용합니다.")]
    [SerializeField] private Image dimImage;
    [SerializeField] private Color dimColor = new Color(0.01f, 0.012f, 0.03f, 0.9f);
    [Tooltip("상점 화면 전용 암전 색입니다. 알파가 1에 가까울수록 뒤의 전투 화면이 덜 보입니다.")]
    [SerializeField] private Color shopDimColor = new Color(0f, 0f, 0f, 0.97f);
    [Tooltip("보상 선택 화면 전용 암전 색입니다. (기본: 완전한 검정)")]
    [SerializeField] private Color rewardDimColor = new Color(0f, 0f, 0f, 1f);
    [SerializeField] private float fadeInDuration = 0.45f;
    [SerializeField] private float fadeOutDuration = 0.35f;

    [Header("VFX Prefabs")]
    [SerializeField] private VisualEffect rewardAuraVfxPrefab;
    [SerializeField] private VisualEffect shopPathVfxPrefab;
    [Tooltip("팝업이 닫힐 때 남은 입자를 바로 지우지 않고 자연스럽게 사라지게 둡니다.")]
    [SerializeField] private bool letParticlesLingerOnClose = true;
    [SerializeField] private float lingerSeconds = 3f;

    [Header("Reward - Light Clusters")]
    [SerializeField] private Color[] rewardAuraColors =
    {
        new Color(1f, 0.78f, 0.38f, 1f),
        new Color(0.45f, 0.85f, 1f, 1f),
        new Color(0.78f, 0.55f, 1f, 1f)
    };
    [SerializeField] private Vector2 rewardAuraBoxSize = new Vector2(240f, 300f);
    [SerializeField] private float rewardHaloSize = 560f;
    [SerializeField, Range(0f, 1f)] private float rewardHaloAlpha = 0.28f;
    [SerializeField] private float rewardVfxIntensity = 1.6f;
    [Tooltip("켜면 물빛 위에 작은 부유 입자(VFX)를 함께 띄웁니다.")]
    [SerializeField] private bool rewardUseParticles = false;

    [Header("Reward - Underwater Caustics")]
    [Tooltip("STS/UI/CausticAura 셰이더 머티리얼. 비우면 셰이더를 찾아 자동 생성합니다(빌드에서는 지정 필요).")]
    [SerializeField] private Material causticMaterial;
    [SerializeField] private Vector2 rewardCausticSize = new Vector2(520f, 600f);
    [SerializeField, Range(0f, 1f)] private float rewardCausticAlpha = 0.95f;
    [Tooltip("코스틱 무늬 밀도(클수록 촘촘).")]
    [SerializeField] private float causticScale = 7f;
    [Tooltip("물결이 일렁이는 속도.")]
    [SerializeField] private float causticSpeed = 0.45f;
    [SerializeField] private float causticBrightness = 2.4f;
    [Tooltip("호버 시 빛무리가 바깥으로 빠지며 상세 정보가 나타나는 속도입니다.")]
    [SerializeField] private float rewardOpenSpeed = 5f;
    [Tooltip("호버 시 빛무리가 바깥으로 넓어지는 비율입니다.")]
    [SerializeField] private float rewardOpenExpand = 0.3f;
    [Tooltip("텍스트 뒤를 어둡게 받쳐주는 그림자 크기입니다.")]
    [SerializeField] private Vector2 rewardShadeSize = new Vector2(420f, 440f);
    [SerializeField, Range(0f, 1f)] private float rewardShadeIdleAlpha = 0.35f;
    [SerializeField, Range(0f, 1f)] private float rewardShadeOpenAlpha = 0.92f;
    [Tooltip("하나에 마우스를 올렸을 때 나머지 빛무리를 이만큼 어둡게 합니다.")]
    [SerializeField, Range(0f, 1f)] private float rewardFocusDim = 0.45f;
    [SerializeField] private float rewardRevealDuration = 0.6f;
    [SerializeField] private float rewardStagger = 0.12f;
    [SerializeField] private float breatheSpeed = 1.3f;

    [Header("Shop - Light Paths")]
    [SerializeField] private Color shopPathColor = new Color(1f, 0.86f, 0.55f, 1f);
    [SerializeField] private Color shopUnavailableColor = new Color(0.45f, 0.5f, 0.62f, 1f);
    [Tooltip("화면 아래 가장자리 기준 광원의 Y 오프셋입니다.")]
    [SerializeField] private float shopSourceOffsetY = -10f;
    [SerializeField] private float shopPathWidth = 280f;
    [SerializeField, Range(0f, 1f)] private float shopPathAlpha = 0.6f;
    [Tooltip("빛길이 상품 중심보다 이만큼 앞에서 멈춥니다.")]
    [SerializeField] private float shopPathEndInset = 30f;
    [SerializeField] private float shopTargetPoolSize = 420f;
    [SerializeField] private float shopSourceGlowSize = 620f;
    [SerializeField] private float shopPathGrowDuration = 0.6f;
    [SerializeField] private float shopPathStagger = 0.12f;
    [SerializeField] private float shopVfxIntensity = 1.4f;
    [SerializeField, Range(0f, 1f)] private float shopUnavailableStrength = 0.35f;
    [Tooltip("마우스를 올렸을 때 두루마리가 펼쳐지는 속도입니다.")]
    [SerializeField] private float shopScrollOpenSpeed = 9f;

    [Header("Hover")]
    [SerializeField] private float hoverBoost = 0.5f;
    [SerializeField] private float hoverLerpSpeed = 10f;

    [Header("Optional Sprites (비우면 코드로 생성)")]
    [SerializeField] private Sprite haloSprite;
    [SerializeField] private Sprite beamSprite;

    [Header("Sorting")]
    [SerializeField] private int vfxSortingOffset = 1;
    [SerializeField] private int foregroundSortingOffset = 2;

    private static readonly int ColorId = Shader.PropertyToID("Color");
    private static readonly int MoteColorId = Shader.PropertyToID("MoteColor");
    private static readonly int BoxCenterId = Shader.PropertyToID("BoxCenter");
    private static readonly int BoxSizeId = Shader.PropertyToID("BoxSize");
    private static readonly int WispRateId = Shader.PropertyToID("WispRate");
    private static readonly int MoteRateId = Shader.PropertyToID("MoteRate");

    private const string CausticShaderName = "STS/UI/CausticAura";
    private const float CausticVisibleRatio = 0.88f;
    // 셰이더가 출렁임 여유분만큼 모양을 사각형 안쪽으로 줄이므로 이미지 크기를 그만큼 키워 보이는 크기를 유지합니다.
    private const float CausticQuadPadding = 1.23f;
    private static readonly int CausticSeedId = Shader.PropertyToID("_Seed");
    private static readonly int CausticScaleId = Shader.PropertyToID("_Scale");
    private static readonly int CausticSpeedId = Shader.PropertyToID("_Speed");
    private static readonly int CausticBrightnessId = Shader.PropertyToID("_Brightness");
    private static readonly int CausticBoostId = Shader.PropertyToID("_Boost");
    private static readonly int CausticOpenId = Shader.PropertyToID("_Open");

    private sealed class SlotFx
    {
        public RectTransform target;
        public bool available = true;
        public float availability = 1f;
        public Color color;
        public float phase;
        public float delay;
        public float reveal;
        public float hover;
        public bool hoverTarget;

        public Image halo;
        public Image core;
        public Image shade;
        public Material causticMaterial;
        public RewardSlotTextFx textFx;
        public ShopSlotScrollFx scrollFx;
        public float open;
        public Image beam;
        public Image pool;

        public VisualEffect vfx;
        public float baseWispRate = -1f;
        public float baseMoteRate = -1f;
    }

    private readonly List<SlotFx> slots = new List<SlotFx>();
    private readonly List<CanvasGroup> foregroundGroups = new List<CanvasGroup>();

    private Canvas parentCanvas;
    private RectTransform backLayer;
    private RectTransform vfxLayer;
    private Image sourceGlow;

    private FxMode mode = FxMode.None;
    private float elapsed;
    private float masterAlpha;

    private bool outroPlaying;
    private float outroElapsed;
    private int outroSelectedIndex = -1;
    private System.Action outroCallback;

    public bool IsOutroPlaying => outroPlaying;

    // ------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------

    /// <summary>
    /// 보상 선택 연출(암전 + 슬롯별 빛무리)을 시작합니다.
    /// </summary>
    public void PlayReward(IReadOnlyList<RectTransform> targets)
    {
        BeginMode(FxMode.Reward);

        for (int i = 0; i < CountOf(targets); i++)
        {
            SlotFx slot = CreateSlot(targets[i], i);
            slot.color = rewardAuraColors != null && rewardAuraColors.Length > 0
                ? rewardAuraColors[i % rewardAuraColors.Length]
                : Color.white;
            slot.delay = fadeInDuration * 0.4f + i * rewardStagger;

            slot.halo = CreateImage("Halo", backLayer, ResolveHaloSprite(), new Vector2(0.5f, 0.5f));
            slot.core = CreateImage("Caustic", backLayer, null, new Vector2(0.5f, 0.5f));
            // 코스틱 위에 깔리는 어두운 받침: 텍스트 가독성용
            slot.shade = CreateImage("Text Shade", backLayer, ResolveHaloSprite(), new Vector2(0.5f, 0.5f));
            slot.causticMaterial = CreateCausticMaterial(i);
            if (slot.causticMaterial != null)
                slot.core.material = slot.causticMaterial;

            if (slot.target != null)
            {
                if (slot.target.TryGetComponent(out ShopSlotScrollFx rewardScrollFx))
                    rewardScrollFx.ExitPresentation();
                slot.textFx = slot.target.GetComponent<RewardSlotTextFx>();
                if (slot.textFx == null)
                    slot.textFx = slot.target.gameObject.AddComponent<RewardSlotTextFx>();
                slot.textFx.EnterPresentation();
            }
            slots.Add(slot);
        }

        LateUpdate();
    }

    /// <summary>
    /// 상점 연출(암전 + 아래 중앙에서 각 상품으로 뻗는 빛길)을 시작합니다.
    /// </summary>
    public void PlayShop(IReadOnlyList<RectTransform> targets, IReadOnlyList<bool> availability)
    {
        BeginMode(FxMode.Shop);
        BuildShopSlots(targets, availability, false);
        LateUpdate();
    }

    /// <summary>
    /// 구매 후 상품 목록/구매 가능 여부가 바뀌었을 때 연출을 갱신합니다. 슬롯 수가 같으면 다시 재생하지 않습니다.
    /// </summary>
    public void UpdateShop(IReadOnlyList<RectTransform> targets, IReadOnlyList<bool> availability)
    {
        if (mode != FxMode.Shop || outroPlaying)
        {
            PlayShop(targets, availability);
            return;
        }

        int count = CountOf(targets);
        bool sameLayout = count == slots.Count;
        for (int i = 0; sameLayout && i < count; i++)
            sameLayout = slots[i].target == targets[i];

        if (sameLayout)
        {
            for (int i = 0; i < count; i++)
                slots[i].available = GetAvailability(availability, i);
            return;
        }

        ClearSlots(false);
        BuildShopSlots(targets, availability, true);
    }

    /// <summary>
    /// 닫힘 연출을 재생하고 끝나면 콜백을 호출합니다. 선택한 슬롯은 한 번 밝게 타오른 뒤 사라집니다.
    /// </summary>
    public void PlayOutro(int selectedIndex, System.Action onComplete)
    {
        if (mode == FxMode.None || !isActiveAndEnabled)
        {
            StopImmediate();
            onComplete?.Invoke();
            return;
        }

        outroPlaying = true;
        outroElapsed = 0f;
        outroSelectedIndex = selectedIndex;
        outroCallback = onComplete;

        foreach (CanvasGroup group in foregroundGroups)
        {
            if (group == null)
                continue;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].vfx == null)
                continue;

            if (i == selectedIndex)
            {
                // 선택된 빛무리는 잠깐 더 짙어졌다가 꺼집니다.
                SetFloatIfPresent(slots[i].vfx, MoteRateId, Mathf.Max(0f, slots[i].baseMoteRate) * 3f);
            }
            else
            {
                slots[i].vfx.Stop();
            }
        }
    }

    /// <summary>
    /// 연출을 즉시 정리합니다.
    /// </summary>
    public void StopImmediate()
    {
        outroPlaying = false;
        outroCallback = null;
        ClearSlots(false);
        mode = FxMode.None;
        masterAlpha = 0f;
        ApplyDim(0f);
        SetForegroundAlpha(1f, true);
    }

    /// <summary>
    /// 버튼 호버/선택 시 해당 슬롯의 빛을 강조합니다.
    /// </summary>
    public void SetHoveredSlot(int index, bool hovered)
    {
        if (index < 0 || index >= slots.Count)
            return;
        slots[index].hoverTarget = hovered;
    }

    // ------------------------------------------------------------------
    // Setup
    // ------------------------------------------------------------------

    private void BeginMode(FxMode newMode)
    {
        EnsureInitialized();

        outroPlaying = false;
        outroCallback = null;
        ClearSlots(false);

        mode = newMode;
        elapsed = 0f;
        masterAlpha = 0f;

        ApplyForegroundSorting();
        SetForegroundAlpha(0f, true);

        if (sourceGlow != null)
            sourceGlow.gameObject.SetActive(newMode == FxMode.Shop);
    }

    private void EnsureInitialized()
    {
        ApplyDefaultAssets();

        if (dimImage == null)
            dimImage = GetComponent<Image>();

        // 기본 UISprite(둥근 모서리, 가장자리 반투명)를 쓰면 화면 가장자리·모서리로 뒷 화면이 비칩니다.
        // 암전용 이미지는 스프라이트 없이 단색 사각형으로 그려 화면 끝까지 빈틈없이 덮습니다.
        if (dimImage != null)
        {
            dimImage.sprite = null;
            dimImage.type = Image.Type.Simple;
        }

        if (parentCanvas == null && transform.parent != null)
            parentCanvas = transform.parent.GetComponentInParent<Canvas>(true);

        if (backLayer == null)
            backLayer = FindOrCreateLayer(BackLayerName, 0);
        if (vfxLayer == null)
            vfxLayer = FindOrCreateLayer(VfxLayerName, 1);

        if (sourceGlow == null)
        {
            sourceGlow = CreateImage("Shop Source Glow", backLayer, ResolveHaloSprite(), new Vector2(0.5f, 0.5f));
            sourceGlow.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 인스펙터에서 비워 둔 프리팹/머티리얼을 Resources/RewardPopupFxSettings 에서 채웁니다.
    /// 덕분에 씬에서 별도로 연결하지 않아도 연출이 동작합니다.
    /// </summary>
    private void ApplyDefaultAssets()
    {
        if (rewardAuraVfxPrefab != null && shopPathVfxPrefab != null && causticMaterial != null)
            return;

        RewardPopupFxSettings settings = RewardPopupFxSettings.LoadDefault();
        if (settings == null)
            return;

        if (rewardAuraVfxPrefab == null)
            rewardAuraVfxPrefab = settings.rewardAuraVfxPrefab;
        if (shopPathVfxPrefab == null)
            shopPathVfxPrefab = settings.shopPathVfxPrefab;
        if (causticMaterial == null)
            causticMaterial = settings.causticMaterial;
    }

    private RectTransform FindOrCreateLayer(string layerName, int siblingIndex)
    {
        Transform existing = transform.Find(layerName);
        RectTransform layer = existing as RectTransform;

        if (layer == null)
        {
            var go = new GameObject(layerName, typeof(RectTransform));
            go.layer = gameObject.layer;
            layer = (RectTransform)go.transform;
            layer.SetParent(transform, false);
        }

        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = Vector2.zero;
        layer.offsetMax = Vector2.zero;
        layer.pivot = new Vector2(0.5f, 0.5f);
        layer.SetSiblingIndex(siblingIndex);
        return layer;
    }

    /// <summary>
    /// 팝업의 기존 자식(버튼, 텍스트)을 VFX보다 위에 그리기 위해 override sorting 캔버스를 부여합니다.
    /// </summary>
    private void ApplyForegroundSorting()
    {
        foregroundGroups.Clear();

        int baseOrder = parentCanvas != null ? parentCanvas.sortingOrder : 0;
        int sortingLayerId = parentCanvas != null ? parentCanvas.sortingLayerID : 0;

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child == backLayer || child == vfxLayer)
                continue;

            Canvas canvas = child.GetComponent<Canvas>();
            if (canvas == null)
                canvas = child.gameObject.AddComponent<Canvas>();

            canvas.overrideSorting = true;
            canvas.sortingLayerID = sortingLayerId;
            canvas.sortingOrder = baseOrder + foregroundSortingOffset;

            if (child.GetComponent<GraphicRaycaster>() == null)
                child.gameObject.AddComponent<GraphicRaycaster>();

            CanvasGroup group = child.GetComponent<CanvasGroup>();
            if (group == null)
                group = child.gameObject.AddComponent<CanvasGroup>();
            foregroundGroups.Add(group);
        }
    }

    private SlotFx CreateSlot(RectTransform target, int index)
    {
        var slot = new SlotFx
        {
            target = target,
            phase = index * 2.1f + UnityEngine.Random.value * 0.5f
        };

        if (target != null)
        {
            RewardSlotHoverRelay relay = target.GetComponent<RewardSlotHoverRelay>();
            if (relay == null)
                relay = target.gameObject.AddComponent<RewardSlotHoverRelay>();
            relay.Bind(this, index);
        }

        return slot;
    }

    private void BuildShopSlots(IReadOnlyList<RectTransform> targets, IReadOnlyList<bool> availability, bool alreadyRevealed)
    {
        for (int i = 0; i < CountOf(targets); i++)
        {
            SlotFx slot = CreateSlot(targets[i], i);
            if (targets[i] != null && targets[i].TryGetComponent(out RewardSlotTextFx shopTextFx))
                shopTextFx.ExitPresentation();
            if (targets[i] != null)
            {
                slot.scrollFx = targets[i].GetComponent<ShopSlotScrollFx>();
                if (slot.scrollFx == null)
                    slot.scrollFx = targets[i].gameObject.AddComponent<ShopSlotScrollFx>();
                slot.scrollFx.EnterPresentation();
            }
            slot.available = GetAvailability(availability, i);
            slot.availability = slot.available ? 1f : 0f;
            slot.color = shopPathColor;
            slot.delay = alreadyRevealed ? -10f : fadeInDuration * 0.35f + i * shopPathStagger;

            slot.beam = CreateImage("Path", backLayer, ResolveBeamSprite(), new Vector2(0.5f, 0f));
            slot.beam.type = Image.Type.Filled;
            slot.beam.fillMethod = Image.FillMethod.Vertical;
            slot.beam.fillOrigin = (int)Image.OriginVertical.Bottom;
            slot.beam.fillAmount = 0f;

            slot.pool = CreateImage("Target Glow", backLayer, ResolveHaloSprite(), new Vector2(0.5f, 0.5f));
            slots.Add(slot);
        }
    }

    private VisualEffect SpawnVfx(VisualEffect prefab)
    {
        if (prefab == null || vfxLayer == null)
            return null;

        VisualEffect instance = Instantiate(prefab, vfxLayer, false);
        instance.transform.localScale = Vector3.one;
        SetLayerRecursively(instance.gameObject, gameObject.layer);

        Renderer vfxRenderer = instance.GetComponent<Renderer>();
        if (vfxRenderer != null && parentCanvas != null)
        {
            vfxRenderer.sortingLayerID = parentCanvas.sortingLayerID;
            vfxRenderer.sortingOrder = parentCanvas.sortingOrder + vfxSortingOffset;
        }

        return instance;
    }

    private void StartSlotVfx(SlotFx slot)
    {
        if (slot.vfx != null)
            return;

        VisualEffect prefab = mode == FxMode.Reward ? rewardAuraVfxPrefab : shopPathVfxPrefab;
        slot.vfx = SpawnVfx(prefab);
        if (slot.vfx == null)
            return;

        float intensity = mode == FxMode.Reward ? rewardVfxIntensity : shopVfxIntensity;
        Color c = slot.color * intensity;
        Color mote = Color.Lerp(slot.color, Color.white, 0.55f) * intensity;
        SetVector3IfPresent(slot.vfx, ColorId, new Vector3(c.r, c.g, c.b));
        SetVector3IfPresent(slot.vfx, MoteColorId, new Vector3(mote.r, mote.g, mote.b));

        if (mode == FxMode.Reward)
        {
            SetVector3IfPresent(slot.vfx, BoxCenterId, Vector3.zero);
            SetVector3IfPresent(slot.vfx, BoxSizeId, new Vector3(rewardAuraBoxSize.x, rewardAuraBoxSize.y, 1f));
        }

        slot.baseWispRate = slot.vfx.HasFloat(WispRateId) ? slot.vfx.GetFloat(WispRateId) : -1f;
        slot.baseMoteRate = slot.vfx.HasFloat(MoteRateId) ? slot.vfx.GetFloat(MoteRateId) : -1f;

        slot.vfx.Reinit();
        slot.vfx.Play();
    }

    // ------------------------------------------------------------------
    // Per-frame update
    // ------------------------------------------------------------------

    private void LateUpdate()
    {
        if (mode == FxMode.None || backLayer == null)
            return;

        float dt = Time.unscaledDeltaTime;
        elapsed += dt;

        if (outroPlaying)
        {
            outroElapsed += dt;
            float k = fadeOutDuration > 0f ? Mathf.Clamp01(outroElapsed / fadeOutDuration) : 1f;
            masterAlpha = 1f - Smooth(k);
        }
        else
        {
            masterAlpha = fadeInDuration > 0f ? Smooth(Mathf.Clamp01(elapsed / fadeInDuration)) : 1f;
        }

        ApplyDim(masterAlpha);
        SetForegroundAlpha(outroPlaying ? masterAlpha : Smooth(Mathf.Clamp01((elapsed - fadeInDuration * 0.5f) / Mathf.Max(0.01f, fadeInDuration))), false);

        if (mode == FxMode.Reward)
            UpdateReward(dt);
        else
            UpdateShop(dt);

        if (outroPlaying && outroElapsed >= fadeOutDuration)
            FinishOutro();
    }

    private void UpdateReward(float dt)
    {
        float time = Time.unscaledTime;

        for (int i = 0; i < slots.Count; i++)
        {
            SlotFx slot = slots[i];
            if (slot.target == null)
                continue;

            // 다른 빛무리가 열려 있으면 이 빛무리는 살짝 어두워져 시선이 모이게 합니다.
            float otherOpen = 0f;
            for (int k = 0; k < slots.Count; k++)
                if (k != i)
                    otherOpen = Mathf.Max(otherOpen, slots[k].open);
            float focus = 1f - rewardFocusDim * Smooth(Mathf.Clamp01(otherOpen)) * (1f - Smooth(slot.open));

            UpdateRevealAndHover(slot, rewardRevealDuration, dt);
            if (rewardUseParticles && slot.reveal > 0f && !outroPlaying)
                StartSlotVfx(slot);

            Vector2 center = ToLayerPoint(backLayer, slot.target);
            float breathe = Mathf.Sin(time * breatheSpeed + slot.phase);
            bool flare = outroPlaying && i == outroSelectedIndex;

            // 호버(또는 선택된 채 닫히는 중)이면 빛무리가 열려 바깥으로 빠집니다.
            bool wantOpen = flare || (slot.hoverTarget && !outroPlaying);
            slot.open = Mathf.Lerp(slot.open, wantOpen ? 1f : 0f, 1f - Mathf.Exp(-rewardOpenSpeed * dt));
            float openEase = Smooth(slot.open);
            float openGrow = 1f + rewardOpenExpand * openEase;
            float outroScale = flare ? 1f + Smooth(Mathf.Clamp01(outroElapsed / Mathf.Max(0.01f, fadeOutDuration))) * 0.35f : 1f;
            float haloSize = rewardHaloSize * Mathf.Lerp(0.7f, 1f, slot.reveal) * (1f + breathe * 0.05f) * openGrow * outroScale;
            SetImage(slot.halo, center, new Vector2(haloSize, haloSize * 1.1f), 0f,
                slot.color, rewardHaloAlpha * slot.reveal * masterAlpha * (0.85f + breathe * 0.15f) * (1f - 0.9f * openEase) * focus);

            // 텍스트 뒤 그림자: 평소엔 옅게, 열리면 중심을 어둡게 비웁니다. (알파 블렌딩이라 뒤의 빛을 가립니다)
            float shadeScale = Mathf.Lerp(0.8f, 1f, openEase) * openGrow;
            SetImage(slot.shade, center, rewardShadeSize * shadeScale, 0f,
                Color.black, Mathf.Lerp(rewardShadeIdleAlpha, rewardShadeOpenAlpha, openEase) * slot.reveal * masterAlpha);

            // 물속 빛무리: 크기가 천천히 출렁이고, 나타날 때 아래에서 위로 살짝 떠오릅니다.
            float sway = Mathf.Sin(time * 0.7f + slot.phase) * 0.03f;
            // 셰이더가 빛을 이미지의 88% 안쪽에서 끝내므로, 보이는 크기가 rewardCausticSize가 되도록 보정합니다.
            Vector2 causticSize = (1f / CausticVisibleRatio) * new Vector2(
                rewardCausticSize.x * (1f + sway),
                rewardCausticSize.y * (1f - sway)) * Mathf.Lerp(0.85f, 1f, slot.reveal) * openGrow * outroScale * CausticQuadPadding;
            Vector2 causticPos = center + new Vector2(0f, (1f - slot.reveal) * -30f);
            SetImage(slot.core, causticPos, causticSize, 0f,
                slot.color, rewardCausticAlpha * slot.reveal * masterAlpha * focus * Mathf.Min(1f, 0.85f + slot.hover * 0.3f + (flare ? 0.3f : 0f)));
            if (slot.causticMaterial != null)
            {
                slot.causticMaterial.SetFloat(CausticBoostId, 1f + (flare ? 0.6f : 0f));
                slot.causticMaterial.SetFloat(CausticOpenId, openEase);
            }

            if (slot.textFx != null)
                slot.textFx.SetState(slot.open, slot.reveal);

            if (slot.vfx != null)
            {
                slot.vfx.transform.localPosition = ToLayerPoint(vfxLayer, slot.target);
                slot.vfx.transform.localRotation = Quaternion.identity;
                if (!outroPlaying)
                    ApplyRates(slot, 1f + slot.hover * 1.2f);
            }
        }
    }

    private void UpdateShop(float dt)
    {
        float time = Time.unscaledTime;
        Rect layerRect = backLayer.rect;
        Vector2 source = new Vector2(layerRect.center.x, layerRect.yMin + shopSourceOffsetY);

        if (sourceGlow != null)
        {
            float pulse = Mathf.Sin(time * breatheSpeed);
            float size = shopSourceGlowSize * (1f + pulse * 0.04f);
            SetImage(sourceGlow, source, new Vector2(size, size * 0.55f), 0f, shopPathColor, 0.55f * masterAlpha * (0.9f + pulse * 0.1f));
        }

        for (int i = 0; i < slots.Count; i++)
        {
            SlotFx slot = slots[i];
            if (slot.target == null)
                continue;

            UpdateRevealAndHover(slot, shopPathGrowDuration, dt);
            slot.availability = Mathf.MoveTowards(slot.availability, slot.available ? 1f : 0f, dt * 3f);

            Vector2 target = ToLayerPoint(backLayer, slot.target);
            Vector2 delta = target - source;
            float distance = Mathf.Max(1f, delta.magnitude - shopPathEndInset);
            float angle = -Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;

            float strength = Mathf.Lerp(shopUnavailableStrength, 1f, slot.availability);
            Color color = Color.Lerp(shopUnavailableColor, slot.color, slot.availability);
            bool flare = outroPlaying && i == outroSelectedIndex;
            float hoverMul = 1f + slot.hover * hoverBoost + (flare ? 0.6f : 0f);
            float shimmer = 0.9f + Mathf.Sin(time * 2.3f + slot.phase) * 0.1f;

            if (slot.beam != null)
            {
                SetImage(slot.beam, source, new Vector2(shopPathWidth * (1f + slot.hover * 0.1f), distance), angle,
                    color, shopPathAlpha * strength * masterAlpha * shimmer * hoverMul);
                slot.beam.fillAmount = slot.reveal;
            }

            float arrive = Smooth(Mathf.Clamp01((slot.reveal - 0.7f) / 0.3f));
            float poolPulse = Mathf.Sin(time * breatheSpeed + slot.phase);
            SetImage(slot.pool, target, new Vector2(shopTargetPoolSize, shopTargetPoolSize * 0.8f) * (1f + poolPulse * 0.04f + slot.hover * 0.08f), 0f,
                color, 0.45f * arrive * strength * masterAlpha * hoverMul);

            // 두루마리: 마우스를 올리면 펼치고, 선택된 채 닫히는 중이면 펼친 상태를 유지합니다.
            bool wantOpen = flare || (slot.hoverTarget && !outroPlaying);
            slot.open = Mathf.Lerp(slot.open, wantOpen ? 1f : 0f, 1f - Mathf.Exp(-shopScrollOpenSpeed * dt));
            if (slot.scrollFx != null)
                slot.scrollFx.SetState(slot.open, slot.reveal, slot.availability);

            if (slot.reveal > 0.05f && !outroPlaying)
                StartSlotVfx(slot);

            if (slot.vfx != null)
            {
                Vector2 vfxSource = new Vector2(vfxLayer.rect.center.x, vfxLayer.rect.yMin + shopSourceOffsetY);
                Vector2 vfxTarget = ToLayerPoint(vfxLayer, slot.target);
                Vector2 vfxDelta = vfxTarget - vfxSource;
                float vfxLength = Mathf.Max(1f, vfxDelta.magnitude - shopPathEndInset) * slot.reveal;

                slot.vfx.transform.localPosition = vfxSource;
                slot.vfx.transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(vfxDelta.x, vfxDelta.y) * Mathf.Rad2Deg);
                SetVector3IfPresent(slot.vfx, BoxCenterId, new Vector3(0f, vfxLength * 0.5f, 0f));
                SetVector3IfPresent(slot.vfx, BoxSizeId, new Vector3(shopPathWidth * 0.4f, vfxLength, 1f));
                if (!outroPlaying)
                    ApplyRates(slot, strength * (1f + slot.hover * 1.2f));
            }
        }
    }

    private void UpdateRevealAndHover(SlotFx slot, float revealDuration, float dt)
    {
        float t = (elapsed - slot.delay) / Mathf.Max(0.01f, revealDuration);
        slot.reveal = Smooth(Mathf.Clamp01(t));
        float hoverGoal = slot.hoverTarget && !outroPlaying ? 1f : 0f;
        slot.hover = Mathf.Lerp(slot.hover, hoverGoal, 1f - Mathf.Exp(-hoverLerpSpeed * dt));
    }

    private void ApplyRates(SlotFx slot, float multiplier)
    {
        if (slot.baseWispRate >= 0f)
            slot.vfx.SetFloat(WispRateId, slot.baseWispRate * multiplier);
        if (slot.baseMoteRate >= 0f)
            slot.vfx.SetFloat(MoteRateId, slot.baseMoteRate * multiplier);
    }

    private void FinishOutro()
    {
        System.Action callback = outroCallback;
        outroPlaying = false;
        outroCallback = null;

        ClearSlots(letParticlesLingerOnClose);
        mode = FxMode.None;
        masterAlpha = 0f;
        ApplyDim(0f);
        SetForegroundAlpha(1f, true);

        callback?.Invoke();
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private void ClearSlots(bool lingerParticles)
    {
        foreach (SlotFx slot in slots)
        {
            DestroyImage(slot.halo);
            DestroyImage(slot.core);
            DestroyImage(slot.shade);
            if (slot.textFx != null)
                slot.textFx.ExitPresentation();
            if (slot.scrollFx != null)
                slot.scrollFx.ExitPresentation();
            if (slot.causticMaterial != null)
                Destroy(slot.causticMaterial);
            DestroyImage(slot.beam);
            DestroyImage(slot.pool);

            if (slot.vfx == null)
                continue;

            if (lingerParticles && parentCanvas != null && Application.isPlaying)
            {
                // 남은 입자가 자연스럽게 사라지도록 캔버스로 옮긴 뒤 수명 후 제거합니다.
                slot.vfx.Stop();
                slot.vfx.transform.SetParent(parentCanvas.transform, true);
                Destroy(slot.vfx.gameObject, lingerSeconds);
            }
            else
            {
                Destroy(slot.vfx.gameObject);
            }
        }

        slots.Clear();

        if (sourceGlow != null)
            SetImageAlpha(sourceGlow, 0f);
    }

    private void ApplyDim(float alpha01)
    {
        if (dimImage == null)
            return;

        Color c = mode == FxMode.Reward ? rewardDimColor : mode == FxMode.Shop ? shopDimColor : dimColor;
        c.a *= alpha01;
        dimImage.color = c;
    }

    private void SetForegroundAlpha(float alpha, bool resetInteraction)
    {
        foreach (CanvasGroup group in foregroundGroups)
        {
            if (group == null)
                continue;
            group.alpha = alpha;
            if (resetInteraction)
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }
        }
    }

    private Image CreateImage(string objectName, RectTransform parent, Sprite sprite, Vector2 pivot)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = pivot;

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, 0f);
        return image;
    }

    private static void SetImage(Image image, Vector2 position, Vector2 size, float angle, Color color, float alpha)
    {
        if (image == null)
            return;

        RectTransform rect = image.rectTransform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        color.a = Mathf.Clamp01(alpha);
        image.color = color;
    }

    private static void SetImageAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }

    private static void DestroyImage(Image image)
    {
        if (image != null)
            Destroy(image.gameObject);
    }

    private static Vector2 ToLayerPoint(RectTransform layer, RectTransform target)
    {
        Vector3 world = target.TransformPoint(target.rect.center);
        return layer.InverseTransformPoint(world);
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private static void SetVector3IfPresent(VisualEffect vfx, int id, Vector3 value)
    {
        if (vfx.HasVector3(id))
            vfx.SetVector3(id, value);
    }

    private static void SetFloatIfPresent(VisualEffect vfx, int id, float value)
    {
        if (vfx.HasFloat(id))
            vfx.SetFloat(id, value);
    }

    private static bool GetAvailability(IReadOnlyList<bool> availability, int index)
    {
        return availability == null || index >= availability.Count || availability[index];
    }

    private static int CountOf<T>(IReadOnlyList<T> list) => list != null ? list.Count : 0;

    private static float Smooth(float t) => t * t * (3f - 2f * t);

    /// <summary>
    /// 슬롯마다 무늬가 다르게 보이도록 시드가 다른 머티리얼 인스턴스를 만듭니다.
    /// </summary>
    private Material CreateCausticMaterial(int index)
    {
        Material source = causticMaterial;
        if (source == null)
        {
            Shader shader = Shader.Find(CausticShaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[RewardPopupFx] Shader '{CausticShaderName}' not found. Assign a caustic material on {name}.");
                return null;
            }
            source = new Material(shader);
        }

        var instance = new Material(source) { name = $"Caustic (slot {index})", hideFlags = HideFlags.DontSave };
        instance.SetFloat(CausticSeedId, index * 17.31f + UnityEngine.Random.value * 5f);
        instance.SetFloat(CausticScaleId, causticScale);
        instance.SetFloat(CausticSpeedId, causticSpeed);
        instance.SetFloat(CausticBrightnessId, causticBrightness);

        if (source != causticMaterial)
            Destroy(source);
        return instance;
    }

    private Sprite ResolveHaloSprite() => haloSprite != null ? haloSprite : RewardFxTextures.RadialGlow;

    private Sprite ResolveBeamSprite() => beamSprite != null ? beamSprite : RewardFxTextures.Beam;

    private void OnDisable()
    {
        // 팝업 루트가 비활성화되는 중이므로 닫힘 콜백(SetActive(false))은 다시 호출하지 않습니다.
        outroCallback = null;
        StopImmediate();
    }
}
