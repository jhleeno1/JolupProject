using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 유닛의 상태별 스프라이트 구분을 정의.
/// </summary>
public enum UnitVisualState
{
    Idle,       // 통상 (호흡 애니메이션 포함)
    Attack,     // 공격 (랜덤 1종 스프라이트 출력)
    Hit,        // 피격 (랜덤 1종 스프라이트 출력)
    Defend      // 수비 (랜덤 1종 스프라이트 출력)
}

/// <summary>
/// 유닛의 비주얼(스프라이트, 스케일링 모션 등)을 데이터 기반으로 단일 관리하는 클래스.
/// 하위 클래스에서 virtual 메서드를 재정의하여 특수 보스 연출 등으로 확장 가능.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class UnitVisual : MonoBehaviour
{
    protected SpriteRenderer spriteRenderer;
    protected Unit attachedUnit;
    protected UnitVisualData visualData;

    protected UnitVisualState currentState = UnitVisualState.Idle;
    protected Coroutine idleCoroutine;

    // 초기 크기 (Update를 통한 스케일 핑퐁 연출 기준점)
    protected Vector3 baseScale = Vector3.one;

    /// <summary>
    /// 초기 데이터 주입 및 이벤트 구독 시작.
    /// 외부 개입 없이, 옵저버 패턴을 통해 독립적으로 움직이기 위한 기초 설정.
    /// </summary>
    public virtual void Initialize(Unit unit, UnitVisualData data)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        visualData = data;
        baseScale = transform.localScale;

        if (attachedUnit != null) UnsubscribeEvents();
        
        attachedUnit = unit;
        SubscribeEvents();
        
        SetState(UnitVisualState.Idle);
    }

    /// <summary>
    /// 유닛 및 배틀 매니저 이벤트 구독. 내부 상태 독립 판단.
    /// </summary>
    protected virtual void SubscribeEvents()
    {
        if (attachedUnit == null) return;
        attachedUnit.OnAttack += HandleAttack;
        attachedUnit.OnHit += HandleHit;
        attachedUnit.OnDefend += HandleDefend;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted += HandleTurnStateChange;
            BattleManager.Instance.OnTurnEnded += HandleTurnStateChange;
        }
    }

    protected virtual void UnsubscribeEvents()
    {
        if (attachedUnit == null) return;
        attachedUnit.OnAttack -= HandleAttack;
        attachedUnit.OnHit -= HandleHit;
        attachedUnit.OnDefend -= HandleDefend;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnTurnStarted -= HandleTurnStateChange;
            BattleManager.Instance.OnTurnEnded -= HandleTurnStateChange;
        }
    }

    // --- 각 관측 시점마다의 상태 변경 핸들러 ---
    
    /// <summary> 턴 진입 및 종료 시 공방 상태를 초기화하고 강제 Idle 전개. </summary>
    protected virtual void HandleTurnStateChange(Unit activeUnit) { SetState(UnitVisualState.Idle); }
    protected virtual void HandleAttack() { SetState(UnitVisualState.Attack); }
    protected virtual void HandleHit() { SetState(UnitVisualState.Hit); }
    protected virtual void HandleDefend() { SetState(UnitVisualState.Defend); }

    protected virtual void OnDestroy()
    {
        UnsubscribeEvents();
    }

    /// <summary>
    /// 상태 전파 및 알맞은 스프라이트 적용 허브.
    /// 기존 Idle 코루틴 중지, 크기(스케일) 초기화 후 데이터 내 스프라이트 랜덤 출력.
    /// </summary>
    protected virtual void SetState(UnitVisualState state)
    {
        if (idleCoroutine != null)
        {
            StopCoroutine(idleCoroutine);
            idleCoroutine = null;
        }

        currentState = state;

        if (visualData == null)
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: visualData is null!");
            return;
        }
        
        if (spriteRenderer == null)
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name}: spriteRenderer is null!");
            return;
        }

        Debug.Log($"[UnitVisual] {gameObject.name} ➡️ State Changed to: {state}");

        switch (currentState)
        {
            case UnitVisualState.Idle:
                transform.localScale = baseScale; // 크기 복구
                SetRandomSprite(visualData.idleSprites, "Idle");
                idleCoroutine = StartCoroutine(IdleAnimationCoroutine());
                break;
            case UnitVisualState.Attack:
                transform.localScale = baseScale;
                SetRandomSprite(visualData.attackSprites, "Attack");
                break;
            case UnitVisualState.Hit:
                transform.localScale = baseScale;
                SetRandomSprite(visualData.hitSprites, "Hit");
                break;
            case UnitVisualState.Defend:
                transform.localScale = baseScale;
                SetRandomSprite(visualData.defendSprites, "Defend");
                break;
        }
    }

    /// <summary>
    /// 목록에서 무작위 1개 이미지를 선택해 SpriteRenderer에 적용 후 디버그 출력.
    /// </summary>
    protected virtual void SetRandomSprite(List<Sprite> sprites, string stateName)
    {
        if (sprites != null && sprites.Count > 0)
        {
            int index = Random.Range(0, sprites.Count);
            spriteRenderer.sprite = sprites[index];
            Debug.Log($"[UnitVisual] {gameObject.name} applied {stateName} sprite (Index: {index}, Name: {sprites[index]?.name})");
        }
        else
        {
            Debug.LogWarning($"[UnitVisual] {gameObject.name} tried to set {stateName} sprite, but the list is null or empty!");
        }
    }

    /// <summary>
    /// 하위 스크립트에서 커스텀 가능한 Idle 애니메이션 코루틴. 프레임 단위 처리.
    /// </summary>
    protected virtual IEnumerator IdleAnimationCoroutine()
    {
        while (true)
        {
            // 1초 단위로 왕복
            float pingpong = Mathf.PingPong(Time.time, 1f); 
            // 1.0 ~ 1.01
            float scaleMultiplier = 1f + (pingpong * 0.01f);
            
            transform.localScale = new Vector3(baseScale.x, baseScale.y * scaleMultiplier, baseScale.z);
            yield return null;
        }
    }
}
