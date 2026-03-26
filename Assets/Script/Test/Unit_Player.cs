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
        if (InventoryManager.Instance != null && InventoryManager.Instance.InventoryActions.Count > 0)
        {
            this.attackActions.Clear();
            this.defenseActions.Clear();
            
            foreach (var invAction in InventoryManager.Instance.InventoryActions)
            {
                // 이번 전투 세션용 카드로 복제 
                DeckAction deckAction = new DeckAction(invAction);
                
                // 생성된 행동(DeckAction)을 유닛 전투 덱에 추가
                if (deckAction.Type == ActionType.Attack)
                    this.attackActions.Add(deckAction);
                else
                    this.defenseActions.Add(deckAction);
            }
            Debug.Log($"[{unitName}] 덱 세팅: 런타임 공격카드 {this.attackActions.Count}장, 수비카드 {this.defenseActions.Count}장 추가됨");
        }
        else if (InventoryManager.Instance != null && this.attackActions.Count > 0)
        {
            Debug.Log($"{InventoryManager.Instance.InventoryActions.Count}개의 카드가 인벤토리에 있지만 플레이어 덱이 초기 상태입니다. 초기 덱을 인벤토리 카드로 덮어씌웁니다.");
            // 인벤토리가 완전히 비어 있으면 처음 시작하는 게임으로 보고 초기 데이터를 마스터 덱에 연동
            foreach (var a in this.attackActions)
                InventoryManager.Instance.AddAction(a.baseAction);
            foreach (var a in this.defenseActions)
                InventoryManager.Instance.AddAction(a.baseAction);
        }
    }
}