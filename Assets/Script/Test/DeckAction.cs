using System;
using UnityEngine;

/// <summary>
/// 전투 세션(이번 배틀) 단위에서만 유지되는 카드(사본) 데이터입니다.
/// 마스터 덱(InventoryAction) 혹은 기본 에셋(Action)에서 전투 시작 시 복사되어 생성되며,
/// 이번 전투 내에만 유지될 코스트 변경(예: 스네코 눈 효과 적용)이나 소모 상태(Exhaust) 등을 보관합니다.
/// </summary>
[Serializable]
public class DeckAction
{
    public Action baseAction;
    public InventoryAction parentInventoryAction; // 어느 마스터 덱 카드에서 파생되었는지 추적 가능

    // 이번 전투 한정 변동치
    public int currentCombatValue;
    public int currentCombatCost;

    // 편의상 이 덱 액션이 공격인지 소모인지
    public ActionType Type => baseAction.type;

    // (확장용) 카드가 전투 중 소모되어 버린 패로도 안가게 될지 등
    public bool isExhausted = false;

    /// <summary>
    /// (적 등을 위해) 원본 Action에서 즉시 DeckAction을 생성합니다.
    /// </summary>
    public DeckAction(Action action)
    {
        this.baseAction = action;
        this.parentInventoryAction = null;
        this.currentCombatValue = action.value;
        this.currentCombatCost = action.cost;
    }

    /// <summary>
    /// 플레이어의 인벤토리 마스터 덱에서 전투 덱으로 복제할 때 생성합니다.
    /// </summary>
    public DeckAction(InventoryAction inventoryAction)
    {
        this.baseAction = inventoryAction.baseAction;
        this.parentInventoryAction = inventoryAction;
        
        // 전투 초기 비용/수치는 인벤토리의 영구 변동치를 가져와 복사합니다.
        this.currentCombatValue = inventoryAction.modifiedValue;
        this.currentCombatCost = inventoryAction.modifiedCost;
    }

    /// <summary>
    /// 이번 전투 동안 한정으로 버프를 더합니다.
    /// </summary>
    public void AddCombatModifier(int valueChange, int costChange)
    {
        currentCombatValue += valueChange;
        currentCombatCost += costChange;
    }
}
