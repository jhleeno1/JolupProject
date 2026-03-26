using System;
using UnityEngine;

// 예시 상태이상: 매 턴 수치만큼의 피해를 받고 수치가 절반 감소
public class StatusEffect_Example : StatusEffect
{
    public override string effectName => "ExampleBurn";

    public StatusEffect_Example(int initialStacks) : base(initialStacks) { }

    public override void OnTurnEnd(Unit target)
    {
        if (stacks > 0)
        {
            Debug.Log($"[{effectName}] 발동! {target.unitName}이(가) {stacks}의 상태이상 피해를 입습니다.");
            target.TakeDamage(stacks);

            // 절반 감소 로직 (C# 정수 나눗셈은 버림 처리됨)
            // ex: 5 -> 2. 감소해야 할 량은 5 - 2 = 3
            int newStacks = stacks / 2;
            int reduceAmount = stacks - newStacks;

            // 관리자를 통해 감소시켜 UI나 이벤트를 갱신합니다.
            target.statusEffects.RemoveEffect(this.GetType(), reduceAmount);
        }
    }
}