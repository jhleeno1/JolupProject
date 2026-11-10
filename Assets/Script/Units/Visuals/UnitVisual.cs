using UnityEngine;
using System.Collections;
using System.Collections.Generic;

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

    /// <summary>유닛 프리팹에 배치된 기본 스프라이트 렌더러입니다.</summary>
    protected SpriteRenderer defaultSpriteRenderer;

    /// <summary>데이터에서 생성한 유닛별 비주얼 프리팹 인스턴스입니다.</summary>
    protected GameObject visualPrefabInstance;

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

    /// <summary>
    /// 유닛과 비주얼 데이터를 연결하고 초기 상태를 재생합니다.
    /// 컴포넌트 참조를 자동 보정해 프리팹 구성 차이를 흡수합니다.
    /// </summary>
    public virtual void Initialize(Unit unit, UnitVisualData data)
    {
        ResolveBaseVisualComponents();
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
    }

    /// <summary>
    /// 지정된 상태의 비주얼 모션을 선택해 재생합니다.
    /// 확장 모션 데이터가 활성화된 상태는 해당 데이터를 우선 적용하고, 그 외 상태는 기존 스프라이트 데이터를 적용합니다.
    /// </summary>
    public virtual void SetState(UnitVisualState state)
    {
        StopStateCoroutines();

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

        Transform instanceTransform = visualPrefabInstance.transform;
        instanceTransform.localPosition = GetVisualLocalPositionForMotion(motion);
        instanceTransform.localRotation = Quaternion.Euler(GetVisualLocalEulerAnglesForMotion(motion));
        instanceTransform.localScale = GetVisualLocalScaleForMotion(motion);

        ResolveActiveVisualComponents();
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
                if (visualData.useAttackPosAnim)
                    posAnimCoroutine = StartCoroutine(PositionBumpCoroutine(visualData.attackPosOffset, visualData.attackPosDuration));
                break;
            case UnitVisualState.Hit:
                SetRandomSprite(visualData.hitSprites, "Hit");
                SpawnRandomEffect(visualData.hitEffects, "Hit");
                if (visualData.useHitPosAnim)
                    posAnimCoroutine = StartCoroutine(PositionBumpCoroutine(visualData.hitPosOffset, visualData.hitPosDuration));
                break;
            case UnitVisualState.Defend:
                SetRandomSprite(visualData.defendSprites, "Defend");
                SpawnRandomEffect(visualData.defendEffects, "Defend");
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
            int index = Random.Range(0, sprites.Count);
            spriteRenderer.sprite = sprites[index];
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
        PoolManager.Instance.Spawn(prefab, transform.position, parent, visualData.effectDuration);

        Debug.Log($"[UnitVisual] {gameObject.name} spawned {stateName} effect. Index: {index}, Name: {prefab.name}");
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
