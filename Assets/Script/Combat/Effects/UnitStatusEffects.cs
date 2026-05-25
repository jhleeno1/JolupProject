using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// 유닛이 보유한 상태이상 목록과 상태이상 이벤트 전달을 관리합니다.
/// 상태이상 추가, 제거, 턴 반응, 전투 문맥 반응을 한 곳에서 처리합니다.
/// </summary>
[System.Serializable]
public class UnitStatusEffects
{
    /// <summary>이 상태이상 목록을 보유한 유닛입니다.</summary>
    private Unit owner;
    
    /// <summary>현재 보유 중인 상태이상 목록입니다.</summary>
    public List<StatusEffect> activeEffects = new List<StatusEffect>();

    /// <summary>상태이상이 추가, 제거, 변경될 때 호출되는 이벤트입니다.</summary>
    public event System.Action OnStatusEffectChanged;

    /// <summary>
    /// 상태이상 목록을 보유할 유닛을 지정하여 컨테이너를 생성합니다.
    /// </summary>
    public UnitStatusEffects(Unit owner)
    {
        this.owner = owner;
    }

    /// <summary>
    /// 새 상태이상을 추가하고 같은 타입의 상태이상이 있으면 수치를 병합합니다.
    /// </summary>
    public void AddEffect(StatusEffect newEffect)
    {
        if (newEffect.stacks <= 0) return;

        Type effectType = newEffect.GetType();
        
        StatusEffect existing = activeEffects.Find(e => e.GetType() == effectType);

        if (existing != null)
        {
            existing.AddStacks(newEffect.stacks);
            Debug.Log($"{owner.unitName}의 {existing.effectName} 상태이상이 {newEffect.stacks}만큼 증가하여 {existing.stacks}스택이 되었습니다.");
        }
        else
        {
            activeEffects.Add(newEffect);
            Debug.Log($"{owner.unitName}에게 {newEffect.effectName} 상태이상이 {newEffect.stacks}만큼 부여되었습니다.");
        }
        
        OnStatusEffectChanged?.Invoke();
    }

    /// <summary>
    /// 상태이상 타입과 수치를 지정하여 상태이상을 감소시키거나 제거합니다.
    /// </summary>
    public void RemoveEffect(Type effectType, int amount = -1)
    {
        StatusEffect existing = activeEffects.Find(e => e.GetType() == effectType);
        if (existing != null)
        {
            if (amount < 0 || existing.stacks <= amount)
            {
                activeEffects.Remove(existing);
                Debug.Log($"{owner.unitName}의 {existing.effectName} 상태이상이 완전히 제거되었습니다.");
            }
            else
            {
                existing.ReduceStacks(amount);
                Debug.Log($"{owner.unitName}의 {existing.effectName} 상태이상이 {amount}만큼 감소하여 {existing.stacks}스택이 되었습니다.");
            }
            OnStatusEffectChanged?.Invoke();
        }
    }

    /// <summary>
    /// 지정한 상태이상 타입의 현재 수치를 반환합니다.
    /// </summary>
    public int GetEffectStacks(Type effectType)
    {
        StatusEffect existing = activeEffects.Find(e => e.GetType() == effectType);
        return existing != null ? existing.stacks : 0;
    }

    /// <summary>
    /// 지정한 상태이상 타입이 현재 적용되어 있는지 반환합니다.
    /// </summary>
    public bool HasEffect(Type effectType)
    {
        return activeEffects.Exists(e => e.GetType() == effectType);
    }

    /// <summary>
    /// 현재 보유한 모든 상태이상을 제거합니다.
    /// </summary>
    public void ClearAllEffects()
    {
        activeEffects.Clear();
        Debug.Log($"{owner.unitName}의 모든 상태이상이 제거되었습니다.");
        OnStatusEffectChanged?.Invoke();
    }

    /// <summary>
    /// 보유한 상태이상에 턴 시작 반응을 전달합니다.
    /// </summary>
    public void OnTurnStart()
    {
        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnTurnStart(owner);
        }
    }

    /// <summary>
    /// 보유한 상태이상에 턴 종료 반응을 전달합니다.
    /// </summary>
    public void OnTurnEnd()
    {
        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnTurnEnd(owner);
        }
    }

    /// <summary>
    /// 보유한 상태이상에 기존 피해 반응을 전달합니다.
    /// </summary>
    public void OnTakeDamage(int damage)
    {
        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnTakeDamage(owner, damage);
        }
    }

    /// <summary>
    /// 보유한 상태이상에 전투 효과 문맥을 전달합니다.
    /// 상태이상은 문맥을 통해 피해량, 행동값, 결과 기록 등을 조정할 수 있습니다.
    /// </summary>
    public void TriggerEffects(CombatEffectContext context)
    {
        if (context == null)
            return;

        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnEffectTrigger(context);
        }
    }
}
