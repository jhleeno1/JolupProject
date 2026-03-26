using UnityEngine;

public class Unit_Player : Unit
{
    private void Awake()
    {
        unitType = UnitType.Ally;
    }

    protected override void HandleTurnStarted(Unit unit)
    {
        base.HandleTurnStarted(unit);
        // 플레이어는 UI를 통해 행동을 선택하므로 자동 장착 로직을 수행하지 않음
    }

    protected override void HandleTargetSelected(Unit target)
    {
        base.HandleTargetSelected(target);
        // 플레이어는 타겟이 되었을 때(수비 시) 자동 장착을 하지 않음
    }

    public override void Init(UnitData data)
    {
        base.Init(data);
        
        // 데이터 초기화 후, 인벤토리에 보관된 행동이 있다면 플레이어의 덱을 그것으로 덮어씌움
        if (PlayerInventory.Instance != null && PlayerInventory.Instance.InventoryActions.Count > 0)
        {
            this.attackActions.Clear();
            this.defenseActions.Clear();
            
            foreach (var invAction in PlayerInventory.Instance.InventoryActions)
            {
                // Action 인스턴스(에셋 복제)를 생성하여 런타임 값으로 사용합니다.
                Action clonedAction = Instantiate(invAction.baseAction);
                clonedAction.value = invAction.modifiedValue;
                clonedAction.cost = invAction.modifiedCost;
                
                // 복제된 행동(Action의 인스턴스)을 유닛 덱에 추가
                if (clonedAction.type == ActionType.Attack)
                    this.attackActions.Add(clonedAction);
                else
                    this.defenseActions.Add(clonedAction);
            }
            Debug.Log($"[{unitName}] 인벤토리 로드: 런타임 Action(공격 {this.attackActions.Count}개, 수비 {this.defenseActions.Count}개) 생성 완료");
        }
        else if (PlayerInventory.Instance != null && this.attackActions.Count > 0)
        {
            // First time loading player: initial data to inventory
            foreach (var a in this.attackActions)
                PlayerInventory.Instance.AddAction(a);
            foreach (var a in this.defenseActions)
                PlayerInventory.Instance.AddAction(a);
        }
    }
}