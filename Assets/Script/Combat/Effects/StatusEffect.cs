using System;
using UnityEngine;

/// <summary>
/// 모든 상태이상의 기반 클래스입니다.
/// 각 상태이상은 전투 문맥을 받아 고유한 반응과 수치 변화를 처리합니다.
/// </summary>
public abstract class StatusEffect
{
    /// <summary>전투 UI와 로그에 표시되는 상태이상 이름입니다.</summary>
    public abstract string effectName { get; }
    
    /// <summary>상태이상의 현재 수치입니다.</summary>
    public int stacks;

    /// <summary>
    /// 초기 수치를 지정하여 상태이상을 생성합니다.
    /// </summary>
    public StatusEffect(int initialStacks)
    {
        this.stacks = initialStacks;
    }

    /// <summary>
    /// 상태이상 수치를 증가시킵니다.
    /// 파생 클래스는 고유한 누적 규칙을 적용할 수 있습니다.
    /// </summary>
    public virtual void AddStacks(int amount)
    {
        if (amount > 0)
        {
            stacks += amount;
        }
    }

    /// <summary>
    /// 상태이상 수치를 감소시킵니다.
    /// 파생 클래스는 고유한 감소 규칙을 적용할 수 있습니다.
    /// </summary>
    public virtual void ReduceStacks(int amount)
    {
        if (amount > 0)
        {
            stacks -= amount;
        }
    }

    /// <summary>
    /// 대상 유닛의 턴 시작 시점에 호출됩니다.
    /// </summary>
    public virtual void OnTurnStart(Unit target) { }

    /// <summary>
    /// 대상 유닛의 턴 종료 시점에 호출됩니다.
    /// </summary>
    public virtual void OnTurnEnd(Unit target) { }

    /// <summary>
    /// 대상 유닛이 피해를 받을 때 호출되는 기존 반응 함수입니다.
    /// </summary>
    public virtual void OnTakeDamage(Unit target, int damage) { }

    /// <summary>
    /// 전투 효과 문맥을 받아 상태이상 고유의 반응을 처리합니다.
    /// 문맥의 유닛, 행동, 피해량, 시점을 참조하여 필요한 값을 조정합니다.
    /// </summary>
    public virtual void OnEffectTrigger(CombatEffectContext context) { }
}
