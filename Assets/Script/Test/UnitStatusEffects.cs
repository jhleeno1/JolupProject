using UnityEngine;
using System;
using System.Collections.Generic;

[System.Serializable]
public class UnitStatusEffects
{
    private Unit owner;
    
    // 현재 보유 중인 상태이상 목록 (다형성 활용)
    public List<StatusEffect> activeEffects = new List<StatusEffect>();

    // 상태이상이 추가되거나 변경될 때 호출되는 이벤트
    public event System.Action OnStatusEffectChanged;

    public UnitStatusEffects(Unit owner)
    {
        this.owner = owner;
    }

    // 다형성을 이용해 하위 클래스 인스턴스(StatusEffect_Poison 등)를 넘겨받음
    public void AddEffect(StatusEffect newEffect)
    {
        if (newEffect.stacks <= 0) return;

        Type effectType = newEffect.GetType();
        
        // 같은 타입(클래스)의 상태이상이 이미 있는지 확인
        StatusEffect existing = activeEffects.Find(e => e.GetType() == effectType);

        if (existing != null)
        {
            // 있으면 스택 병합
            existing.AddStacks(newEffect.stacks);
            Debug.Log($"{owner.unitName}의 {existing.effectName} 상태이상이 {newEffect.stacks}만큼 증가하여 {existing.stacks}스택이 되었습니다.");
        }
        else
        {
            // 없으면 새로 추가
            activeEffects.Add(newEffect);
            Debug.Log($"{owner.unitName}에게 {newEffect.effectName} 상태이상이 {newEffect.stacks}만큼 부여되었습니다.");
        }
        
        OnStatusEffectChanged?.Invoke();
    }

    // 상태이상 타입명을 이용한 제거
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

    public int GetEffectStacks(Type effectType)
    {
        StatusEffect existing = activeEffects.Find(e => e.GetType() == effectType);
        return existing != null ? existing.stacks : 0;
    }

    public bool HasEffect(Type effectType)
    {
        return activeEffects.Exists(e => e.GetType() == effectType);
    }

    public void ClearAllEffects()
    {
        activeEffects.Clear();
        Debug.Log($"{owner.unitName}의 모든 상태이상이 제거되었습니다.");
        OnStatusEffectChanged?.Invoke();
    }

    // 이벤트
    
    public void OnTurnStart()
    {
        // 순회 중 리스트 변경(예: 타이머 만료로 인한 삭제)을 대비하여 ToArray() 사용
        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnTurnStart(owner);
        }
    }

    public void OnTurnEnd()
    {
        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnTurnEnd(owner);
        }
    }

    public void OnTakeDamage(int damage)
    {
        foreach (var effect in activeEffects.ToArray())
        {
            effect.OnTakeDamage(owner, damage);
        }
    }
}
