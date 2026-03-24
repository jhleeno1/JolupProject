using UnityEngine;

[CreateAssetMenu(fileName = "HealOnFirstTurn", menuName = "ScriptableObjects/Relic/Effects/HealOnFirstTurn")]
public class RelicEffect_HealOnFirstTurn : RelicEffect
{
    public int healAmount = 5;

    public override void ApplyEffect(Relic ownerRelic, params object[] args)
    {
        Unit activeUnit = args[0] as Unit;
                int maxHeal = activeUnit.maxHp - activeUnit.currentHp;
                int actualHeal = Mathf.Min(healAmount, maxHeal);
                
                if (actualHeal > 0)
                {
                    activeUnit.currentHp += actualHeal;
                    
                }
Debug.Log("AAA");
                Debug.Log($"<color=orange>[유물 효과]</color> {ownerRelic.relicName} 발동! 첫 턴 체력 {actualHeal} 회복. (현재 체력: {activeUnit.currentHp})");
    }
}