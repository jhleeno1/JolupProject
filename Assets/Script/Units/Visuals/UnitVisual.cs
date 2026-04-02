using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum UnitVisualState
{
    Idle,       // 통상
    Attack,     // 공격
    Hit,        // 피격
    Defend      // 수비
}

[RequireComponent(typeof(SpriteRenderer))]
public class UnitVisual : MonoBehaviour
{
    protected SpriteRenderer spriteRenderer;
    protected Unit attachedUnit;
    protected UnitVisualData visualData;

    protected UnitVisualState currentState = UnitVisualState.Idle;

    // 초기 크기 (pingpong 계산용)
    protected Vector3 baseScale = Vector3.one;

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

    protected virtual void HandleTurnStateChange(Unit activeUnit) { SetState(UnitVisualState.Idle); }
    protected virtual void HandleAttack() { SetState(UnitVisualState.Attack); }
    protected virtual void HandleHit() { SetState(UnitVisualState.Hit); }
    protected virtual void HandleDefend() { SetState(UnitVisualState.Defend); }

    protected virtual void OnDestroy()
    {
        UnsubscribeEvents();
    }

    protected virtual void SetState(UnitVisualState state)
    {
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

    protected virtual void Update()
    {
        if (currentState == UnitVisualState.Idle)
        {
            // 1초 단위로 왕복
            float pingpong = Mathf.PingPong(Time.time, 1f); 
            // 1.0 ~ 1.01
            float scaleMultiplier = 1f + (pingpong * 0.01f);
            
            transform.localScale = new Vector3(baseScale.x, baseScale.y * scaleMultiplier, baseScale.z);
        }
    }
}
