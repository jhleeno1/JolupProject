using UnityEngine;

[System.Serializable]
public class ActionInstance
{
    public Action baseAction; // 원본 데이터 참조
    public DeckAction sourceDeckAction; // 전투 중 덱 카드 정보 참조
    
    // 런타임 변동 값들 (효과에 의해 변경될 수 있음)
    public int currentValue;
    public int currentCost;
    public int lastUseCost;
    public bool isExecuted = false;

    public ActionInstance(DeckAction deckAction)
    {
        this.baseAction = deckAction.baseAction;
        this.sourceDeckAction = deckAction;
        this.currentValue = deckAction.currentCombatValue;
        this.currentCost = deckAction.currentCombatCost;
        this.lastUseCost = deckAction.currentCombatCost;
    }

    // 장착 시점에 발동하는 효과 처리
    public void TriggerOnEquipped(Unit owner, int myIndex)
    {
        if (baseAction.effects == null) return;
        
        foreach (var effect in baseAction.effects)
        {
            if (effect.timing == ActionEffect.TriggerTiming.OnEquipped)
                effect.ApplyEffect(this, owner, myIndex);
        }
    }

    // 실행 시점에 발동하는 효과 처리
    public void TriggerOnExecuted(Unit owner, int myIndex)
    {
        if (baseAction.effects == null) return;

        foreach (var effect in baseAction.effects)
        {
            if (effect.timing == ActionEffect.TriggerTiming.OnExecuted)
                effect.ApplyEffect(this, owner, myIndex);
        }
    }
}
