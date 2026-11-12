using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;

/// <summary>
/// 유닛의 전투 표현 상태를 정의합니다.
/// </summary>
public enum UnitVisualState
{
    /// <summary>대기 상태 표현입니다.</summary>
    Idle,
    /// <summary>공격 상태 표현입니다.</summary>
    Attack,
    /// <summary>피격 상태 표현입니다.</summary>
    Hit,
    /// <summary>방어 상태 표현입니다.</summary>
    Defend
}

/// <summary>
/// 유닛의 상태별 비주얼을 데이터 기반으로 재생하는 컴포넌트입니다.
/// 스프라이트와 애니메이터 기반 모션을 상태별로 선택해 같은 상태 전환 흐름 안에서 처리합니다.
/// </summary>
public class UnitVisual : MonoBehaviour
{
    /// <summary>비주얼 프리팹 인스턴스가 배치될 부모 Transform입니다.</summary>
    [SerializeField] protected Transform visualRoot;

    /// <summary>스프라이트 방식에서 이미지를 표시할 렌더러입니다.</summary>
    [SerializeField] protected SpriteRenderer spriteRenderer;

    /// <summary>애니메이터 방식에서 상태나 트리거를 재생할 대상입니다.</summary>
    [SerializeField] protected Animator animator;

    /// <summary>스프라이트가 깊이를 쓰게 해서, 뒤를 지나가는 3D 이펙트가 스프라이트에 가려지게 할지 여부입니다.</summary>
    [Tooltip("켜면 유닛 스프라이트가 불투명한 부분의 깊이를 씁니다. 캐릭터 뒤를 지나는 이펙트(검격 궤적 등)가 스프라이트에 자연스럽게 가려집니다.")]
    [SerializeField] protected bool writeSpriteDepth = true;

    private const string SpriteDepthMaterialPath = "STS_SpriteDepthWrite";
    private const string SpriteDepthShaderName = "STS/Sprite Depth Write";
    private static Material spriteDepthMaterial;

    /// <summary>유닛 프리팹에 배치된 기본 스프라이트 렌더러입니다.</summary>
    protected SpriteRenderer defaultSpriteRenderer;

    /// <summary>데이터에서 생성한 유닛별 비주얼 프리팹 인스턴스입니다.</summary>
    protected GameObject visualPrefabInstance;

    /// <summary>상태별로 직전에 선택된 스프라이트입니다. 같은 모션이 반복될 때 다른 스프라이트를 우선 고르는 데 사용합니다.</summary>
    private readonly Dictionary<string, Sprite> lastPickedSprites = new Dictionary<string, Sprite>();

    private struct RecentEffect
    {
        public GameObject instance;
        public float time;
    }

    /// <summary>같은 추가 이펙트가 이 시간(초) 안에 다시 요청되면 새로 만들지 않고 기존 것을 다시 재생합니다.</summary>
    private const float duplicateEffectWindow = 0.6f;
    private readonly Dictionary<GameObject, RecentEffect> recentExtraEffects = new Dictionary<GameObject, RecentEffect>();

    /// <summary>현재 생성된 비주얼 프리팹의 원본 에셋입니다.</summary>
    protected GameObject activeVisualPrefabSource;

    /// <summary>초기화 시 연결된 유닛입니다.</summary>
    protected Unit attachedUnit;

    /// <summary>상태별 비주얼 리소스와 재생 설정 데이터입니다.</summary>
    protected UnitVisualData visualData;

    public bool DefendOnResultOnly => visualData != null && visualData.defendOnResultOnly;

    /// <summary>현재 적용 중인 비주얼 상태입니다.</summary>
    protected UnitVisualState currentState = UnitVisualState.Idle;

    /// <summary>Idle 호흡 모션 코루틴 참조입니다.</summary>
    protected Coroutine idleCoroutine;

    /// <summary>초기 로컬 스케일입니다.</summary>
    protected Vector3 baseScale = Vector3.one;

    /// <summary>초기 로컬 위치입니다.</summary>
    protected Vector3 baseLocalPosition = Vector3.zero;

    /// <summary>위치 왕복 모션 코루틴 참조입니다.</summary>
    protected Coroutine posAnimCoroutine;

    private Coroutine stateReturnCoroutine;
    private SpriteRenderer reactionRenderer;
    private Bounds idleLocalBounds;
    private bool hasIdleBounds;

    /// <summary>스프라이트 렌더러의 초기 활성화 상태입니다.</summary>
    protected bool initialSpriteRendererEnabled;

    /// <summary>이펙트를 유닛 렌더러 중 가장 앞의 정렬값보다 얼마나 더 앞에 둘지 정하는 여유값입니다.</summary>
    protected const int EffectSortingOrderPadding = 10;

    /// <summary>스폰된 적이 있는 이펙트 인스턴스입니다. 유닛 정렬값 계산에서 제외합니다.</summary>
    private static readonly HashSet<GameObject> spawnedEffectInstances = new HashSet<GameObject>();

    /// <summary>풀에서 재사용되는 이펙트 렌더러의 원래 정렬 순서입니다.</summary>
    private static readonly Dictionary<Renderer, int> effectOriginalSortingOrders = new Dictionary<Renderer, int>();

    /// <summary>모션 전환 흐림 잔상을 담는 씬 루트 오브젝트입니다. 유닛 계층 밖에 두어 렌더러 탐색에 섞이지 않게 합니다.</summary>
    private Transform blurGhostRoot;

    /// <summary>재사용되는 잔상 렌더러 목록입니다.</summary>
    private readonly List<SpriteRenderer> blurGhostPool = new List<SpriteRenderer>();

    /// <summary>현재 흐림 연출이 따라가는 원본 스프라이트 렌더러 목록입니다.</summary>
    private readonly List<SpriteRenderer> blurSources = new List<SpriteRenderer>();

    /// <summary>흐림 연출 경과 시간입니다. 음수이면 재생 중이 아닙니다.</summary>
    private float blurElapsed = -1f;

    /// <summary>첫 단계 잔상의 월드 기준 퍼짐 거리입니다.</summary>
    private float blurBaseSpread;

    /// <summary>잔상을 원본 파츠 전체보다 앞에 그리기 위해 더하는 정렬 순서 값입니다.</summary>
    private int blurOrderShift;

    /// <summary>
    /// 유닛과 비주얼 데이터를 연결하고 초기 상태를 재생합니다.
    /// 컴포넌트 참조를 자동 보정해 프리팹 구성 차이를 흡수합니다.
    /// </summary>
    public virtual void Initialize(Unit unit, UnitVisualData data)
    {
        ResolveBaseVisualComponents();
        ApplySpriteDepthMaterial(gameObject);
        visualData = data;
        baseScale = transform.localScale;
        baseLocalPosition = transform.localPosition;
        initialSpriteRendererEnabled = defaultSpriteRenderer != null && defaultSpriteRenderer.enabled;

        if (attachedUnit != null)
            UnsubscribeEvents();

        attachedUnit = unit;
        SubscribeEvents();

        SetState(UnitVisualState.Idle);
    }

    /// <summary>
    /// 비주얼 상태 변경에 필요한 외부 이벤트를 연결하는 확장 지점입니다.
    /// </summary>
    protected virtual void SubscribeEvents()
    {
    }

    /// <summary>
    /// 비주얼 상태 변경에 필요한 외부 이벤트 연결을 정리하는 확장 지점입니다.
    /// </summary>
    protected virtual void UnsubscribeEvents()
    {
    }

    /// <summary>
    /// 턴 상태 변화 시 Idle 상태 표현을 적용합니다.
    /// </summary>
    protected virtual void HandleTurnStateChange(Unit activeUnit)
    {
        SetState(UnitVisualState.Idle);
    }

    /// <summary>
    /// 공격 표현 상태를 적용합니다.
    /// </summary>
    protected virtual void HandleAttack()
    {
        SetState(UnitVisualState.Attack);
    }

    /// <summary>
    /// 피격 표현 상태를 적용합니다.
    /// </summary>
    protected virtual void HandleHit()
    {
        SetState(UnitVisualState.Hit);
    }

    /// <summary>
    /// 방어 표현 상태를 적용합니다.
    /// </summary>
    protected virtual void HandleDefend()
    {
        SetState(UnitVisualState.Defend);
    }

    /// <summary>
    /// 컴포넌트 해제 시 연결된 이벤트를 정리합니다.
    /// </summary>
    protected virtual void OnDestroy()
    {
        UnsubscribeEvents();
        ReleaseVisualPrefabInstance();

        if (blurGhostRoot != null)
            Destroy(blurGhostRoot.gameObject);
    }

    /// <summary>
    /// 지정된 상태의 비주얼 모션을 선택해 재생합니다.
    /// 확장 모션 데이터가 활성화된 상태는 해당 데이터를 우선 적용하고, 그 외 상태는 기존 스프라이트 데이터를 적용합니다.
    /// </summary>
    public virtual void SetState(UnitVisualState state)
    {
        Sprite previousSprite = GetDisplayedSprite();

        StopStateCoroutines();
        StopTransitionBlur();

        UnitVisualState previousState = currentState;
        currentState = state;

        if (visualData == null)
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: visualData is null.");
            return;
        }

        ResetTransformPose();
        if (reactionRenderer != null)
            reactionRenderer.gameObject.SetActive(false);

        UnitVisualMotionData motion = GetMotionData(state);
        if (motion != null && motion.enabled)
        {
            PlayMotionData(state, motion);
        }
        else
        {
            PlayLegacyState(state);
        }

        if (ShouldPlayTransitionBlur(state, previousState, previousSprite))
            StartTransitionBlur();

        if (state == UnitVisualState.Hit && visualData.returnToIdleAfterHit)
            stateReturnCoroutine = StartCoroutine(ReturnToIdleAfter(state, visualData.hitDisplayDuration));
        else if (state != UnitVisualState.Idle && motion != null && motion.enabled && motion.returnToIdle)
            stateReturnCoroutine = StartCoroutine(ReturnToIdleAfter(state, motion.displayDuration));
    }

    private IEnumerator ReturnToIdleAfter(UnitVisualState state, float duration)
    {
        yield return new WaitForSeconds(Mathf.Max(0.01f, duration));
        stateReturnCoroutine = null;
        if (currentState == state)
            SetState(UnitVisualState.Idle);
    }

    protected virtual void OnDisable()
    {
        StopStateCoroutines();
        StopTransitionBlur();
    }

    protected virtual void LateUpdate()
    {
        UpdateTransitionBlur();
    }

    /// <summary>
    /// 상태 전환 시 흐림 연출을 재생할지 판단합니다.
    /// 다른 상태로 바뀌면 항상 재생하고, 같은 행동 모션이 이어지면 표시 스프라이트가 바뀐 경우에만 재생합니다.
    /// </summary>
    protected virtual bool ShouldPlayTransitionBlur(UnitVisualState state, UnitVisualState previousState, Sprite previousSprite)
    {
        if (state == UnitVisualState.Idle)
            return false;

        if (state != previousState)
            return true;

        if (visualData == null || !visualData.transitionBlurOnSpriteChange)
            return false;

        Sprite currentSprite = GetDisplayedSprite();
        return currentSprite != null && currentSprite != previousSprite;
    }

    /// <summary>
    /// 현재 화면에 표시 중인 주 스프라이트를 반환합니다. 보이지 않으면 null입니다.
    /// </summary>
    protected virtual Sprite GetDisplayedSprite()
    {
        if (spriteRenderer == null || !spriteRenderer.enabled || !spriteRenderer.gameObject.activeInHierarchy)
            return null;

        return spriteRenderer.sprite;
    }

    /// <summary>
    /// 현재 보이는 스프라이트 위에 사방으로 퍼진 반투명 잔상을 겹쳐 흐릿하게 만든 뒤,
    /// 정해진 단계 수만큼 딱딱 끊어서 잔상을 모아 선명한 상태로 돌아오는 연출을 시작합니다.
    /// </summary>
    protected virtual void StartTransitionBlur()
    {
        StopTransitionBlur();

        if (visualData == null || !visualData.useTransitionBlur
            || visualData.transitionBlurAlpha <= 0f || visualData.transitionBlurSpread <= 0f)
            return;

        bool hasBounds = false;
        Bounds bounds = default;
        int minOrder = int.MaxValue;
        int maxOrder = int.MinValue;

        foreach (SpriteRenderer source in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!source.enabled || source.sprite == null || IsEffectRenderer(source))
                continue;

            blurSources.Add(source);
            minOrder = Mathf.Min(minOrder, source.sortingOrder);
            maxOrder = Mathf.Max(maxOrder, source.sortingOrder);

            if (!hasBounds)
            {
                bounds = source.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(source.bounds);
            }
        }

        if (blurSources.Count == 0)
            return;

        blurBaseSpread = bounds.size.y * visualData.transitionBlurSpread;
        blurOrderShift = maxOrder - minOrder + 1;

        if (blurGhostRoot == null)
            blurGhostRoot = new GameObject($"{gameObject.name} Blur Ghosts").transform;

        int needed = blurSources.Count * Mathf.Max(1, visualData.transitionBlurGhostCount);
        blurGhostPool.RemoveAll(ghost => ghost == null);
        while (blurGhostPool.Count < needed)
        {
            GameObject ghostObject = new GameObject("Blur Ghost");
            ghostObject.transform.SetParent(blurGhostRoot, false);
            ghostObject.SetActive(false);
            blurGhostPool.Add(ghostObject.AddComponent<SpriteRenderer>());
        }

        blurElapsed = 0f;
    }

    /// <summary>
    /// 잔상을 원본 스프라이트에 맞춰 갱신하고, 경과 시간에 따라 단계별로 퍼짐 거리를 줄입니다.
    /// Animator가 스프라이트를 바꾼 뒤에 따라가도록 LateUpdate에서 호출합니다.
    /// </summary>
    protected virtual void UpdateTransitionBlur()
    {
        if (blurElapsed < 0f || visualData == null)
            return;

        float duration = Mathf.Max(0.01f, visualData.transitionBlurDuration);
        if (blurElapsed >= duration)
        {
            StopTransitionBlur();
            return;
        }

        int steps = Mathf.Max(1, visualData.transitionBlurSteps);
        int step = Mathf.Min(steps - 1, Mathf.FloorToInt(blurElapsed / duration * steps));
        float spread = blurBaseSpread * (steps - step) / steps;

        Camera cam = Camera.main;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        Vector3 up = cam != null ? cam.transform.up : Vector3.up;

        int ghostCount = Mathf.Max(1, visualData.transitionBlurGhostCount);
        int index = 0;
        foreach (SpriteRenderer source in blurSources)
        {
            bool visible = source != null && source.enabled && source.gameObject.activeInHierarchy && source.sprite != null;
            for (int g = 0; g < ghostCount; g++, index++)
            {
                if (index >= blurGhostPool.Count)
                    break;

                SpriteRenderer ghost = blurGhostPool[index];
                if (ghost == null)
                    continue;

                if (!visible)
                {
                    ghost.gameObject.SetActive(false);
                    continue;
                }

                float angle = (g + 0.5f) / ghostCount * Mathf.PI * 2f;
                Vector3 offset = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * spread;

                Transform sourceTransform = source.transform;
                Transform ghostTransform = ghost.transform;
                ghostTransform.SetPositionAndRotation(sourceTransform.position + offset, sourceTransform.rotation);
                ghostTransform.localScale = sourceTransform.lossyScale;

                ghost.gameObject.layer = source.gameObject.layer;
                ghost.sprite = source.sprite;
                ghost.flipX = source.flipX;
                ghost.flipY = source.flipY;
                ghost.drawMode = source.drawMode;
                if (source.drawMode != SpriteDrawMode.Simple)
                    ghost.size = source.size;
                ghost.sharedMaterial = source.sharedMaterial;
                ghost.maskInteraction = source.maskInteraction;
                ghost.sortingLayerID = source.sortingLayerID;
                ghost.sortingOrder = source.sortingOrder + blurOrderShift;

                Color color = source.color;
                color.a *= visualData.transitionBlurAlpha;
                ghost.color = color;

                ghost.gameObject.SetActive(true);
            }
        }

        blurElapsed += Time.deltaTime;
    }

    /// <summary>
    /// 흐림 연출을 즉시 끝내고 모든 잔상을 숨깁니다.
    /// </summary>
    protected virtual void StopTransitionBlur()
    {
        blurElapsed = -1f;
        blurSources.Clear();

        foreach (SpriteRenderer ghost in blurGhostPool)
        {
            if (ghost != null)
                ghost.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 유닛 프리팹 안에서 기본 스프라이트 렌더러와 기본 애니메이터 참조를 찾습니다.
    /// </summary>
    protected virtual void ResolveBaseVisualComponents()
    {
        if (visualRoot == null)
            visualRoot = transform;

        if (defaultSpriteRenderer == null)
            defaultSpriteRenderer = spriteRenderer != null ? spriteRenderer : GetComponentInChildren<SpriteRenderer>(true);

        if (animator == null && visualPrefabInstance == null)
            animator = GetComponentInChildren<Animator>(true);

        spriteRenderer = defaultSpriteRenderer;
    }

    /// <summary>
    /// 모션 데이터에 맞는 비주얼 프리팹 인스턴스를 준비합니다.
    /// </summary>
    protected virtual void PrepareVisualPrefabForMotion(UnitVisualMotionData motion)
    {
        GameObject prefab = GetVisualPrefabForMotion(motion);
        if (activeVisualPrefabSource == prefab && visualPrefabInstance != null)
        {
            visualPrefabInstance.SetActive(true);
            ResolveActiveVisualComponents();
            return;
        }

        ReleaseVisualPrefabInstance();
        activeVisualPrefabSource = prefab;

        if (prefab == null)
        {
            spriteRenderer = defaultSpriteRenderer;
            animator = null;
            return;
        }

        if (visualRoot == null)
            visualRoot = transform;

        visualPrefabInstance = Instantiate(prefab, visualRoot);
        visualPrefabInstance.name = prefab.name;
        ApplyLayerRecursively(visualPrefabInstance, gameObject.layer);
        ApplySpriteDepthMaterial(visualPrefabInstance);

        Transform instanceTransform = visualPrefabInstance.transform;
        instanceTransform.localPosition = GetVisualLocalPositionForMotion(motion);
        instanceTransform.localRotation = Quaternion.Euler(GetVisualLocalEulerAnglesForMotion(motion));
        instanceTransform.localScale = GetVisualLocalScaleForMotion(motion);

        ResolveActiveVisualComponents();
    }

    /// <summary>
    /// 기본 스프라이트 머티리얼을 쓰는 렌더러를 '깊이를 쓰는 스프라이트' 머티리얼로 바꿉니다.
    /// 보이는 모습은 기존 Sprite-Unlit과 같고, 불투명한 픽셀의 깊이만 추가로 기록됩니다.
    /// 직접 만든 머티리얼(셰이더 그래프 등)을 쓰는 렌더러는 건드리지 않습니다.
    /// </summary>
    protected virtual void ApplySpriteDepthMaterial(GameObject target)
    {
        if (!writeSpriteDepth || target == null)
            return;

        Material depthMaterial = GetSpriteDepthMaterial();
        if (depthMaterial == null)
            return;

        foreach (SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Material current = sr.sharedMaterial;
            if (current == depthMaterial)
                continue;

            string shaderName = current != null && current.shader != null ? current.shader.name : string.Empty;
            bool isDefaultSprite = current == null
                || shaderName.EndsWith("Sprite-Lit-Default")
                || shaderName.EndsWith("Sprite-Unlit-Default")
                || shaderName == "Sprites/Default";
            if (isDefaultSprite)
                sr.sharedMaterial = depthMaterial;
        }
    }

    private static Material GetSpriteDepthMaterial()
    {
        if (spriteDepthMaterial != null)
            return spriteDepthMaterial;

        spriteDepthMaterial = Resources.Load<Material>(SpriteDepthMaterialPath);
        if (spriteDepthMaterial == null)
        {
            Shader shader = Shader.Find(SpriteDepthShaderName);
            if (shader != null)
                spriteDepthMaterial = new Material(shader) { name = "STS_SpriteDepthWrite (Runtime)" };
            else
                Debug.LogWarning($"[UnitVisual] '{SpriteDepthShaderName}' shader not found. Sprites will not occlude effects.");
        }

        return spriteDepthMaterial;
    }

    /// <summary>
    /// 생성된 비주얼 프리팹 계층 전체에 기준 레이어를 적용합니다.
    /// </summary>
    protected virtual void ApplyLayerRecursively(GameObject target, int layer)
    {
        if (target == null)
            return;

        target.layer = layer;
        foreach (Transform child in target.transform)
            ApplyLayerRecursively(child.gameObject, layer);
    }

    /// <summary>
    /// 활성 비주얼 프리팹 인스턴스 안에서 재생 대상 컴포넌트를 찾습니다.
    /// </summary>
    protected virtual void ResolveActiveVisualComponents()
    {
        if (visualPrefabInstance == null)
        {
            spriteRenderer = defaultSpriteRenderer;
            animator = null;
            return;
        }

        animator = visualPrefabInstance.GetComponentInChildren<Animator>(true);
        spriteRenderer = animator == null ? visualPrefabInstance.GetComponentInChildren<SpriteRenderer>(true) : defaultSpriteRenderer;
    }

    /// <summary>
    /// 모션 데이터에 지정된 비주얼 프리팹을 반환합니다.
    /// </summary>
    protected virtual GameObject GetVisualPrefabForMotion(UnitVisualMotionData motion)
    {
        if (motion != null)
            return motion.visualPrefab;

        return null;
    }

    /// <summary>
    /// 모션 데이터에 지정된 비주얼 프리팹 로컬 위치를 반환합니다.
    /// </summary>
    protected virtual Vector3 GetVisualLocalPositionForMotion(UnitVisualMotionData motion)
    {
        if (motion != null)
            return motion.visualLocalPosition;

        return Vector3.zero;
    }

    /// <summary>
    /// 모션 데이터에 지정된 비주얼 프리팹 로컬 회전값을 반환합니다.
    /// </summary>
    protected virtual Vector3 GetVisualLocalEulerAnglesForMotion(UnitVisualMotionData motion)
    {
        if (motion != null)
            return motion.visualLocalEulerAngles;

        return Vector3.zero;
    }

    /// <summary>
    /// 모션 데이터에 지정된 비주얼 프리팹 로컬 스케일을 반환합니다.
    /// </summary>
    protected virtual Vector3 GetVisualLocalScaleForMotion(UnitVisualMotionData motion)
    {
        if (motion != null)
            return motion.visualLocalScale;

        return Vector3.one;
    }

    /// <summary>
    /// 런타임에 생성된 비주얼 프리팹 인스턴스를 정리합니다.
    /// </summary>
    protected virtual void ReleaseVisualPrefabInstance()
    {
        if (visualPrefabInstance == null)
            return;

        visualPrefabInstance.SetActive(false);
        Destroy(visualPrefabInstance);
        visualPrefabInstance = null;
        activeVisualPrefabSource = null;
        animator = null;
        spriteRenderer = defaultSpriteRenderer;
    }

    /// <summary>
    /// 상태 전환 시 실행 중인 상태 코루틴을 정리합니다.
    /// </summary>
    protected virtual void StopStateCoroutines()
    {
        if (stateReturnCoroutine != null)
        {
            StopCoroutine(stateReturnCoroutine);
            stateReturnCoroutine = null;
        }

        if (idleCoroutine != null)
        {
            StopCoroutine(idleCoroutine);
            idleCoroutine = null;
        }

        if (posAnimCoroutine != null)
        {
            StopCoroutine(posAnimCoroutine);
            posAnimCoroutine = null;
        }
    }

    /// <summary>
    /// 비주얼 루트의 위치와 스케일을 초기 기준값으로 복구합니다.
    /// </summary>
    protected virtual void ResetTransformPose()
    {
        transform.localScale = baseScale;
        transform.localPosition = baseLocalPosition;
    }

    /// <summary>
    /// 상태에 대응하는 확장 모션 데이터를 반환합니다.
    /// </summary>
    protected virtual UnitVisualMotionData GetMotionData(UnitVisualState state)
    {
        switch (state)
        {
            case UnitVisualState.Idle:
                return visualData.idleMotion;
            case UnitVisualState.Attack:
                return visualData.attackMotion;
            case UnitVisualState.Hit:
                return visualData.hitMotion;
            case UnitVisualState.Defend:
                return visualData.defendMotion;
            default:
                return null;
        }
    }

    /// <summary>
    /// 확장 모션 데이터에 정의된 방식으로 상태 표현을 재생합니다.
    /// </summary>
    protected virtual void PlayMotionData(UnitVisualState state, UnitVisualMotionData motion)
    {
        if (motion.motionMode == UnitVisualMotionMode.Sprite && motion.fitSpriteToIdlePrefab)
        {
            PlayFittedSprite(state, motion);
            return;
        }

        PrepareVisualPrefabForMotion(motion);

        switch (motion.motionMode)
        {
            case UnitVisualMotionMode.Sprite:
                SetRendererMode(true, false);
                SetRandomSprite(motion.sprites, state.ToString());
                break;
            case UnitVisualMotionMode.AnimatorState:
                SetRendererMode(false, true);
                PlayAnimatorState(motion, state.ToString());
                break;
            case UnitVisualMotionMode.AnimatorTrigger:
                SetRendererMode(false, true);
                PlayAnimatorTrigger(motion, state.ToString());
                break;
        }

        SpawnRandomEffect(motion.effects, state.ToString());
        SpawnAllEffects(motion.extraEffects, state.ToString());
        PlayOptionalMotionAnimations(state, motion.usePositionAnimation, motion.positionOffset, motion.positionDuration, motion.useIdleBreathingAnimation);
    }

    // 일반 적에서만 선택적으로 사용합니다. 기존 대기 프리팹과 Animator를 보존합니다.
    private void PlayFittedSprite(UnitVisualState state, UnitVisualMotionData motion)
    {
        if (visualPrefabInstance == null)
            PrepareVisualPrefabForMotion(visualData.idleMotion);

        if (visualPrefabInstance != null && visualPrefabInstance.activeSelf)
        {
            hasIdleBounds = false;
            foreach (SpriteRenderer renderer in visualPrefabInstance.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!renderer.enabled || renderer.sprite == null) continue;
                Bounds bounds = renderer.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = visualRoot.InverseTransformPoint(bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                    if (!hasIdleBounds) { idleLocalBounds = new Bounds(point, Vector3.zero); hasIdleBounds = true; }
                    else idleLocalBounds.Encapsulate(point);
                }
            }
            visualPrefabInstance.SetActive(false);
        }

        if (reactionRenderer == null)
        {
            GameObject reaction = new GameObject("Reaction Sprite");
            reaction.layer = gameObject.layer;
            reaction.transform.SetParent(visualRoot, false);
            reactionRenderer = reaction.AddComponent<SpriteRenderer>();
            ApplySpriteDepthMaterial(reaction);
            if (defaultSpriteRenderer != null)
            {
                reactionRenderer.sharedMaterial = defaultSpriteRenderer.sharedMaterial;
                reactionRenderer.sortingLayerID = defaultSpriteRenderer.sortingLayerID;
                reactionRenderer.sortingOrder = defaultSpriteRenderer.sortingOrder;
            }
        }
        if (defaultSpriteRenderer != null) defaultSpriteRenderer.enabled = false;
        reactionRenderer.gameObject.SetActive(true);
        spriteRenderer = reactionRenderer;
        SetRandomSprite(motion.sprites, state.ToString());

        Vector3 localForward = visualRoot.InverseTransformVector(GetOpponentDirection());
        reactionRenderer.flipX = localForward.x > 0f;
        Transform reactionTransform = reactionRenderer.transform;
        reactionTransform.localScale = Vector3.one;
        reactionTransform.localPosition = Vector3.zero;
        if (hasIdleBounds && reactionRenderer.sprite != null)
        {
            // Tight mesh vertices exclude transparent margins in the supplied PNG.
            Vector2[] vertices = reactionRenderer.sprite.vertices;
            Bounds spriteBounds = reactionRenderer.sprite.bounds;
            if (vertices.Length > 0)
            {
                spriteBounds = new Bounds(vertices[0], Vector3.zero);
                foreach (Vector2 vertex in vertices) spriteBounds.Encapsulate(vertex);
            }
            float scale = idleLocalBounds.size.y / Mathf.Max(0.001f, spriteBounds.size.y);
            reactionTransform.localScale = Vector3.one * scale;
            float centerX = spriteBounds.center.x * (reactionRenderer.flipX ? -1f : 1f);
            reactionTransform.localPosition = new Vector3(idleLocalBounds.center.x - centerX * scale,
                idleLocalBounds.min.y - spriteBounds.min.y * scale, idleLocalBounds.center.z);
        }

        Vector3 offset = motion.positionOffset;
        if (motion.positionRelativeToOpponent)
        {
            Vector3 worldOffset = GetOpponentDirection() * offset.x + Vector3.up * offset.y + Vector3.forward * offset.z;
            offset = transform.parent != null ? transform.parent.InverseTransformVector(worldOffset) : worldOffset;
        }
        float duration = motion.returnToIdle ? Mathf.Min(motion.positionDuration, motion.displayDuration) : motion.positionDuration;
        PlayOptionalMotionAnimations(state, motion.usePositionAnimation, offset, duration, false);
        SpawnRandomEffect(motion.effects, state.ToString());
        SpawnAllEffects(motion.extraEffects, state.ToString());
    }

    private Vector3 GetOpponentDirection()
    {
        bool enemy = attachedUnit == null || attachedUnit.unitType == Unit.UnitType.Enemy;
        Unit nearest = null;
        float distance = float.PositiveInfinity;
        if (attachedUnit != null && BattleManager.Instance != null)
        {
            List<Unit> opponents = enemy ? BattleManager.Instance.field.allies : BattleManager.Instance.field.enemies;
            foreach (Unit opponent in opponents)
            {
                if (opponent == null || !opponent.gameObject.activeInHierarchy) continue;
                float candidate = (opponent.transform.position - attachedUnit.transform.position).sqrMagnitude;
                if (candidate < distance) { distance = candidate; nearest = opponent; }
            }
        }
        float deltaX = nearest != null ? nearest.transform.position.x - attachedUnit.transform.position.x : 0f;
        return Vector3.right * (Mathf.Abs(deltaX) > 0.001f ? Mathf.Sign(deltaX) : (enemy ? -1f : 1f));
    }

    /// <summary>
    /// 기존 스프라이트 기반 상태 표현을 재생합니다.
    /// </summary>
    protected virtual void PlayLegacyState(UnitVisualState state)
    {
        PrepareVisualPrefabForMotion(null);
        SetRendererMode(true, false);

        switch (state)
        {
            case UnitVisualState.Idle:
                SetRandomSprite(visualData.idleSprites, "Idle");
                SpawnRandomEffect(visualData.idleEffects, "Idle");
                idleCoroutine = StartCoroutine(IdleAnimationCoroutine());
                break;
            case UnitVisualState.Attack:
                SetRandomSprite(visualData.attackSprites, "Attack");
                SpawnRandomEffect(visualData.attackEffects, "Attack");
                SpawnAllEffects(visualData.attackExtraEffects, "Attack");
                SpawnAllEffects(GetSpriteBoundEffects(visualData.attackSpriteEffects, spriteRenderer != null ? spriteRenderer.sprite : null), "Attack");
                if (visualData.useAttackPosAnim)
                    posAnimCoroutine = StartCoroutine(PositionBumpCoroutine(visualData.attackPosOffset, visualData.attackPosDuration));
                break;
            case UnitVisualState.Hit:
                SetRandomSprite(visualData.hitSprites, "Hit");
                SpawnRandomEffect(visualData.hitEffects, "Hit");
                SpawnAllEffects(visualData.hitExtraEffects, "Hit");
                if (visualData.useHitPosAnim)
                    posAnimCoroutine = StartCoroutine(PositionBumpCoroutine(visualData.hitPosOffset, visualData.hitPosDuration));
                break;
            case UnitVisualState.Defend:
                SetRandomSprite(visualData.defendSprites, "Defend");
                SpawnRandomEffect(visualData.defendEffects, "Defend");
                SpawnAllEffects(visualData.defendExtraEffects, "Defend");
                if (visualData.useDefendPosAnim)
                    posAnimCoroutine = StartCoroutine(PositionBumpCoroutine(visualData.defendPosOffset, visualData.defendPosDuration));
                break;
        }
    }

    /// <summary>
    /// 상태에 필요한 보조 위치 모션과 Idle 호흡 모션을 재생합니다.
    /// </summary>
    protected virtual void PlayOptionalMotionAnimations(UnitVisualState state, bool usePositionAnimation, Vector3 positionOffset, float positionDuration, bool useIdleBreathingAnimation)
    {
        if (usePositionAnimation)
            posAnimCoroutine = StartCoroutine(PositionBumpCoroutine(positionOffset, positionDuration));

        if (state == UnitVisualState.Idle && useIdleBreathingAnimation)
            idleCoroutine = StartCoroutine(IdleAnimationCoroutine());
    }

    /// <summary>
    /// 스프라이트 렌더러와 애니메이터의 표시 상태를 전환합니다.
    /// </summary>
    protected virtual void SetRendererMode(bool showSprite, bool showAnimator)
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = showSprite && (spriteRenderer != defaultSpriteRenderer || initialSpriteRendererEnabled);

        if (animator != null)
        {
            animator.enabled = showAnimator;
            if (animator.gameObject != gameObject)
                animator.gameObject.SetActive(showAnimator);
        }
    }

    /// <summary>
    /// 애니메이터 상태 이름을 기준으로 애니메이션을 재생합니다.
    /// </summary>
    protected virtual void PlayAnimatorState(UnitVisualMotionData motion, string stateName)
    {
        if (!PrepareAnimator(motion, stateName))
            return;

        if (string.IsNullOrWhiteSpace(motion.animatorStateName))
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: {stateName} animator state name is empty.");
            return;
        }

        animator.Play(motion.animatorStateName, 0, 0f);
    }

    /// <summary>
    /// 애니메이터 Trigger 파라미터를 기준으로 애니메이션 전이를 요청합니다.
    /// </summary>
    protected virtual void PlayAnimatorTrigger(UnitVisualMotionData motion, string stateName)
    {
        if (!PrepareAnimator(motion, stateName))
            return;

        if (string.IsNullOrWhiteSpace(motion.animatorTriggerName))
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: {stateName} animator trigger name is empty.");
            return;
        }

        animator.ResetTrigger(motion.animatorTriggerName);
        animator.SetTrigger(motion.animatorTriggerName);
    }

    /// <summary>
    /// 애니메이터 재생에 필요한 참조와 Controller를 준비합니다.
    /// </summary>
    protected virtual bool PrepareAnimator(UnitVisualMotionData motion, string stateName)
    {
        if (animator == null)
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: {stateName} animator is missing.");
            return false;
        }

        if (motion.animatorController != null && animator.runtimeAnimatorController != motion.animatorController)
            animator.runtimeAnimatorController = motion.animatorController;

        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: {stateName} animator controller is missing.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 스프라이트 목록에서 사용할 인덱스를 고릅니다.
    /// 설정된 확률로 직전에 같은 상태에서 나온 스프라이트를 제외한 후보 중에서 고르고, 그 외에는 전체에서 무작위로 고릅니다.
    /// </summary>
    protected virtual int PickSpriteIndex(List<Sprite> sprites, string stateName)
    {
        int count = sprites.Count;
        float chance = visualData != null ? visualData.differentSpriteChance : 0f;

        if (count > 1 && chance > 0f
            && lastPickedSprites.TryGetValue(stateName, out Sprite lastSprite) && lastSprite != null
            && Random.value < chance)
        {
            List<int> candidates = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                if (sprites[i] != lastSprite)
                    candidates.Add(i);
            }

            if (candidates.Count > 0)
                return candidates[Random.Range(0, candidates.Count)];
        }

        return Random.Range(0, count);
    }

    /// <summary>
    /// 목록에서 무작위 이미지를 선택해 스프라이트 렌더러에 적용합니다.
    /// </summary>
    protected virtual void SetRandomSprite(List<Sprite> sprites, string stateName)
    {
        if (spriteRenderer == null)
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: {stateName} sprite renderer is missing.");
            return;
        }

        if (sprites != null && sprites.Count > 0)
        {
            int index = PickSpriteIndex(sprites, stateName);
            spriteRenderer.sprite = sprites[index];
            lastPickedSprites[stateName] = sprites[index];
            Debug.Log($"[UnitVisual] {gameObject.name} applied {stateName} sprite. Index: {index}, Name: {sprites[index]?.name}");
            return;
        }

        Debug.LogWarning($"[UnitVisual] {gameObject.name}: {stateName} sprite list is empty.");
    }

    /// <summary>
    /// 목록에서 무작위 이펙트를 선택해 풀 매니저로 생성합니다.
    /// </summary>
    protected virtual void SpawnRandomEffect(List<GameObject> effects, string stateName)
    {
        if (effects == null || effects.Count == 0)
            return;

        if (PoolManager.Instance == null)
        {
            Debug.LogWarning("[UnitVisual] PoolManager instance is missing.");
            return;
        }

        int index = Random.Range(0, effects.Count);
        GameObject prefab = effects[index];
        if (prefab == null)
            return;

        Transform parent = visualData.effectParentToUnit ? transform : null;
        GameObject effectInstance = PoolManager.Instance.Spawn(prefab, transform.position, parent, visualData.effectDuration);
        BringEffectToFront(effectInstance);

        Debug.Log($"[UnitVisual] {gameObject.name} spawned {stateName} effect. Index: {index}, Name: {prefab.name}");
    }

    /// <summary>
    /// 목록의 이펙트를 모두 풀 매니저로 생성합니다. 무작위 이펙트 위에 겹쳐 재생하는 추가 이펙트용입니다.
    /// </summary>
    /// <summary>
    /// 현재 표시 중인 스프라이트에 연결된 전용 이펙트 목록을 찾습니다. 없으면 null입니다.
    /// </summary>
    protected static List<GameObject> GetSpriteBoundEffects(List<SpriteEffectBinding> bindings, Sprite sprite)
    {
        if (bindings == null || sprite == null)
            return null;

        foreach (SpriteEffectBinding binding in bindings)
        {
            if (binding != null && binding.sprite == sprite)
                return binding.effects;
        }

        return null;
    }

    protected virtual void SpawnAllEffects(List<GameObject> effects, string stateName)
    {
        if (effects == null || effects.Count == 0)
            return;

        if (PoolManager.Instance == null)
        {
            Debug.LogWarning("[UnitVisual] PoolManager instance is missing.");
            return;
        }

        Transform parent = visualData.effectParentToUnit ? transform : null;
        foreach (GameObject prefab in effects)
        {
            if (prefab == null)
                continue;

            // 같은 상태가 짧은 간격으로 연달아 들어오면(예: 가드 → 회피 스프라이트) 같은 이펙트가 겹쳐 두 개 생기므로,
            // 방금 만든 인스턴스가 아직 살아 있으면 새로 만들지 않고 그 인스턴스를 현재 포즈 기준으로 다시 배치·재생합니다.
            if (recentExtraEffects.TryGetValue(prefab, out RecentEffect recent)
                && recent.instance != null && recent.instance.activeInHierarchy
                && Time.time - recent.time < duplicateEffectWindow)
            {
                SlashVfx replay = recent.instance.GetComponent<SlashVfx>();
                if (replay != null)
                    replay.Replay();
                Debug.Log($"[UnitVisual] {gameObject.name} reused {stateName} extra effect: {prefab.name}");
                continue;
            }

            GameObject effectInstance = PoolManager.Instance.Spawn(prefab, transform.position, parent, visualData.effectDuration);
            BringEffectToFront(effectInstance);
            Debug.Log($"[UnitVisual] {gameObject.name} spawned {stateName} extra effect: {prefab.name}");
            recentExtraEffects[prefab] = new RecentEffect { instance = effectInstance, time = Time.time };
        }
    }

    /// <summary>
    /// 스폰된 이펙트가 전투 중인 모든 유닛 스프라이트보다 앞에 그려지도록 정렬 레이어와 순서를 맞춥니다.
    /// 이펙트 내부 렌더러끼리의 상대 순서는 프리팹 원본 값을 기준으로 유지합니다.
    /// </summary>
    protected virtual void BringEffectToFront(GameObject effectInstance)
    {
        if (effectInstance == null)
            return;

        spawnedEffectInstances.RemoveWhere(instance => instance == null);
        spawnedEffectInstances.Add(effectInstance);

        if (!TryGetFrontmostUnitSorting(effectInstance.transform, out int sortingLayerId, out int frontmostOrder))
            return;

        int baseOrder = frontmostOrder + EffectSortingOrderPadding;

        SortingGroup effectGroup = effectInstance.GetComponent<SortingGroup>();
        if (effectGroup != null)
        {
            effectGroup.sortingLayerID = sortingLayerId;
            effectGroup.sortingOrder = baseOrder;
            return;
        }

        Renderer[] renderers = effectInstance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        int minOriginalOrder = int.MaxValue;
        foreach (Renderer renderer in renderers)
        {
            if (!effectOriginalSortingOrders.TryGetValue(renderer, out int originalOrder))
            {
                originalOrder = renderer.sortingOrder;
                effectOriginalSortingOrders[renderer] = originalOrder;
            }

            minOriginalOrder = Mathf.Min(minOriginalOrder, originalOrder);
        }

        foreach (Renderer renderer in renderers)
        {
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = baseOrder + (effectOriginalSortingOrders[renderer] - minOriginalOrder);
        }
    }

    /// <summary>
    /// 씬의 모든 유닛 비주얼 렌더러 중 가장 앞에 그려지는 정렬 레이어와 순서를 찾습니다.
    /// 이펙트가 SortingGroup 바깥에 있으면 해당 그룹의 정렬값을 기준으로 비교합니다.
    /// </summary>
    protected virtual bool TryGetFrontmostUnitSorting(Transform effectTransform, out int sortingLayerId, out int sortingOrder)
    {
        sortingLayerId = 0;
        sortingOrder = 0;
        bool found = false;
        int bestLayerValue = int.MinValue;

        UnitVisual[] unitVisuals = FindObjectsByType<UnitVisual>(FindObjectsSortMode.None);
        foreach (UnitVisual unitVisual in unitVisuals)
        {
            foreach (Renderer renderer in unitVisual.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || IsEffectRenderer(renderer))
                    continue;

                int layerId = renderer.sortingLayerID;
                int order = renderer.sortingOrder;

                SortingGroup group = renderer.GetComponentInParent<SortingGroup>();
                if (group != null && group.enabled && !effectTransform.IsChildOf(group.transform))
                {
                    layerId = group.sortingLayerID;
                    order = group.sortingOrder;
                }

                int layerValue = SortingLayer.GetLayerValueFromID(layerId);
                if (!found || layerValue > bestLayerValue || (layerValue == bestLayerValue && order > sortingOrder))
                {
                    found = true;
                    bestLayerValue = layerValue;
                    sortingLayerId = layerId;
                    sortingOrder = order;
                }
            }
        }

        return found;
    }

    /// <summary>
    /// 렌더러가 스폰된 이펙트 인스턴스에 속하는지 확인합니다.
    /// </summary>
    private static bool IsEffectRenderer(Renderer renderer)
    {
        foreach (GameObject effect in spawnedEffectInstances)
        {
            if (effect != null && renderer.transform.IsChildOf(effect.transform))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Idle 상태에서 사용할 기본 호흡 모션을 프레임 단위로 적용합니다.
    /// </summary>
    protected virtual IEnumerator IdleAnimationCoroutine()
    {
        while (true)
        {
            float pingpong = Mathf.PingPong(Time.time, 1f);
            float scaleMultiplier = 1f + (pingpong * 0.01f);

            transform.localScale = new Vector3(baseScale.x, baseScale.y * scaleMultiplier, baseScale.z);
            yield return null;
        }
    }

    /// <summary>
    /// 지정된 오프셋을 향해 이동한 뒤 기준 위치로 돌아오는 위치 모션을 재생합니다.
    /// </summary>
    protected virtual IEnumerator PositionBumpCoroutine(Vector3 offset, float totalDuration)
    {
        float safeDuration = Mathf.Max(0.01f, totalDuration);
        float halfDuration = safeDuration / 2f;
        Vector3 targetPos = baseLocalPosition + offset;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            t = t * t * (3f - 2f * t);
            transform.localPosition = Vector3.Lerp(baseLocalPosition, targetPos, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            t = t * t * (3f - 2f * t);
            transform.localPosition = Vector3.Lerp(targetPos, baseLocalPosition, t);
            yield return null;
        }

        transform.localPosition = baseLocalPosition;
        posAnimCoroutine = null;
    }
}
