using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어가 획득한 기본 행동(Action) 및 변조된 행동 데이터(ActionInstance)를 저장하고 관리하는 인벤토리 클래스입니다.
/// </summary>
public class InventoryManager : Singleton<InventoryManager>
{
    [Header("보유 중인 행동 목록 (덱/인벤토리)")]
    [SerializeField]
    private List<InventoryAction> _inventoryActions = new List<InventoryAction>();

    public IReadOnlyList<InventoryAction> InventoryActions => _inventoryActions;

    protected override void Awake()
    {
        base.Awake();
        // 씬 전환 시에도 파괴되지 않도록 설정 (루프/세션 유지)
        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    /// <summary>
    /// 기본 Action 객체를 인벤토리에 추가합니다.
    /// 추가 시 InventoryAction으로 변환되어 고유한 변동 값을 가질 수 있게 됩니다.
    /// </summary>
    public InventoryAction AddAction(Action baseAction)
    {
        if (baseAction == null) return null;

        InventoryAction newInstance = new InventoryAction(baseAction);
        _inventoryActions.Add(newInstance);
        
        Debug.Log($"[PlayerInventory] 새로운 행동 추가: {baseAction.name} (기본값: {newInstance.modifiedValue}, 코스트: {newInstance.modifiedCost})");
        return newInstance;
    }

    /// <summary>
    /// 이미 변조가 적용된 InventoryAction 데이터를 인벤토리에 바로 추가합니다.
    /// 예: 이벤트나 랜덤 강화로 수치가 변형된 행동을 획득했을 때 등.
    /// </summary>
    public void AddModifiedAction(InventoryAction modifiedAction)
    {
        if (modifiedAction == null) return;

        _inventoryActions.Add(modifiedAction);
        Debug.Log($"[PlayerInventory] 변조된 행동 추가: {modifiedAction.baseAction.name} (현재값: {modifiedAction.modifiedValue}, 코스트: {modifiedAction.modifiedCost})");
    }

    /// <summary>
    /// 인벤토리에서 특정 InventoryAction을 제거합니다.
    /// </summary>
    public bool RemoveAction(InventoryAction actionInstance)
    {
        if (_inventoryActions.Contains(actionInstance))
        {
            _inventoryActions.Remove(actionInstance);
            Debug.Log($"[PlayerInventory] 행동 제거: {actionInstance.baseAction.name}");
            return true;
        }
        return false;
    }

    /// <summary>
    /// 인벤토리에 있는 행동들을 반환합니다. 
    /// 전투 진입 전 덱을 구성할 때 활용할 수 있습니다.
    /// </summary>
    public List<InventoryAction> GetAllActions()
    {
        return new List<InventoryAction>(_inventoryActions);
    }
    
    /// <summary>
    /// 인벤토리 데이터를 초기화합니다. (새 게임 시작 시 등)
    /// </summary>
    public void ClearInventory()
    {
        _inventoryActions.Clear();
        Debug.Log("[PlayerInventory] 인벤토리가 초기화되었습니다.");
    }
    
    /// <summary>
    /// 새 게임을 위한 인벤토리를 준비합니다.
    /// </summary>
    public void InitializeNewInventory()
    {
        ClearInventory();
        Debug.Log("[PlayerInventory] 새 게임 인벤토리 초기화 완료.");
    }

    /// <summary>
    /// 세이브 파일에 저장된 인벤토리 상태를 복구합니다.
    /// </summary>
    public void InitializeFromLoad(List<InventoryAction> loadedActions)
    {
        ClearInventory();
        if (loadedActions != null)
        {
            _inventoryActions.AddRange(loadedActions);
            Debug.Log($"[PlayerInventory] 세이브 인벤토리 로드 완료. (총 {loadedActions.Count}개 행동)");
        }
    }
}
