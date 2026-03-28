using System;
using UnityEngine;

// 모든 상태이상의 부모가 될 추상 클래스
public abstract class StatusEffect
{
    // 자식 클래스에서 강제 구현해야 하는 이름 프로퍼티
    public abstract string effectName { get; }
    
    public int stacks;

    public StatusEffect(int initialStacks)
    {
        this.stacks = initialStacks;
    }

    // 중첩 추가 (필요 시 자식 클래스에서 오버라이드하여, 중첩 방식 변경 가능. 예: 최대치 제한 등)
    public virtual void AddStacks(int amount)
    {
        if (amount > 0)
        {
            stacks += amount;
        }
    }

    // 중첩 감소
    public virtual void ReduceStacks(int amount)
    {
        if (amount > 0)
        {
            stacks -= amount;
        }
    }

    // 이벤트 훅
    public virtual void OnTurnStart(Unit target) { }
    public virtual void OnTurnEnd(Unit target) { }
    public virtual void OnTakeDamage(Unit target, int damage) { }
}
