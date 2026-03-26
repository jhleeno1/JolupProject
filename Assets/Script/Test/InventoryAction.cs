using System;
using UnityEngine;

/// <summary>
/// 플레이어의 덱(인벤토리)에 보관되는 행동 데이터입니다.
/// 원본 Action(ScriptableObject)을 참조하며, 이벤트나 강화를 통해 영구적으로 변형된 수치를 보관합니다.
/// 런타임에 ActionInstance로 변환되어 전투에 사용됩니다.
/// </summary>
[Serializable]
public class InventoryAction
{
    public Action baseAction;

    // 영구적으로 강화/변형된 수치들 (기본값은 baseAction을 따름)
    public int modifiedValue;
    public int modifiedCost;

    public InventoryAction(Action action)
    {
        this.baseAction = action;
        this.modifiedValue = action.value;
        this.modifiedCost = action.cost;
    }

    /// <summary>
    /// 영구적으로 변화된 수치나 패널티를 더해주는 편의 메서드입니다.
    /// </summary>
    public void AddModifier(int valueChange, int costChange)
    {
        modifiedValue += valueChange;
        modifiedCost += costChange;
        
        Debug.Log($"[{baseAction.name}] 영구적 수치 변동: Value {valueChange}, Cost {costChange} (현재결과: Value {modifiedValue}, Cost {modifiedCost})");
    }
}
