using UnityEngine;

/// <summary>
/// 전투 중 실제로 장착되어 처리되는 행동 인스턴스입니다.
/// 원본 행동 데이터를 참조하면서 전투 중 변동되는 값과 실행 상태를 보관합니다.
/// </summary>
[System.Serializable]
public class ActionInstance
{
    /// <summary>이 인스턴스가 참조하는 원본 행동 데이터입니다.</summary>
    public Action baseAction;

    /// <summary>전투 중 덱에 포함된 행동 데이터입니다.</summary>
    public DeckAction sourceDeckAction;
    
    /// <summary>전투 중 보정이 반영된 행동 값입니다.</summary>
    public int currentValue;

    /// <summary>전투 중 보정이 반영된 기본 사용 비용입니다.</summary>
    public int currentCost;

    /// <summary>가장 최근 실행 시 실제로 소모한 비용입니다.</summary>
    public int lastUseCost;

    /// <summary>현재 턴에서 이 행동이 실행되었는지 나타내는 값입니다.</summary>
    public bool isExecuted = false;

    /// <summary>
    /// 덱 행동 데이터를 기반으로 전투용 행동 인스턴스를 생성합니다.
    /// 원본 행동의 현재 전투 값을 복사하여 이후 효과 처리에서 독립적으로 변경할 수 있게 합니다.
    /// </summary>
    public ActionInstance(DeckAction deckAction)
    {
        this.baseAction = deckAction.baseAction;
        this.sourceDeckAction = deckAction;
        this.currentValue = deckAction.currentCombatValue;
        this.currentCost = deckAction.currentCombatCost;
        this.lastUseCost = deckAction.currentCombatCost;
    }

    /// <summary>
    /// 장착 시점에 반응하는 액션 이펙트를 처리합니다.
    /// </summary>
    public void TriggerOnEquipped(Unit owner, int myIndex)
    {
        ActionEffectContext context = new ActionEffectContext
        {
            timing = ActionEffect.TriggerTiming.OnEquipped,
            owner = owner,
            selfAction = this,
            actionIndex = myIndex
        };

        TriggerEffects(ActionEffect.TriggerTiming.OnEquipped, context);
    }

    /// <summary>
    /// 기존 실행 시점에 반응하는 액션 이펙트를 처리합니다.
    /// </summary>
    public void TriggerOnExecuted(Unit owner, int myIndex)
    {
        ActionEffectContext context = new ActionEffectContext
        {
            timing = ActionEffect.TriggerTiming.OnExecuted,
            owner = owner,
            selfAction = this,
            actionIndex = myIndex
        };

        TriggerEffects(ActionEffect.TriggerTiming.OnExecuted, context);
    }

    /// <summary>
    /// 지정된 발동 시점과 문맥에 맞는 액션 이펙트를 순서대로 실행합니다.
    /// </summary>
    public void TriggerEffects(ActionEffect.TriggerTiming timing, ActionEffectContext context)
    {
        if (baseAction == null || baseAction.effects == null)
            return;

        foreach (var effect in baseAction.effects)
        {
            if (effect == null || effect.timing != timing)
                continue;

            if (context != null)
                context.timing = timing;

            ActionEffectContext previousContext = ActionEffectContext.Current;
            ActionEffectContext.PushCurrent(context);

            try
            {
                effect.ApplyEffect(context);
            }
            finally
            {
                ActionEffectContext.RestoreCurrent(previousContext);
            }
        }
    }
}
