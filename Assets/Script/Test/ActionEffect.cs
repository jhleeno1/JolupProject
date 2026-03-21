using UnityEngine;

[System.Serializable]
public abstract class ActionEffect
{
    // 효과가 발동하는 시점
    public enum TriggerTiming
    {
        OnEquipped, // 슬롯에 장착될 때 (예: 내 다음 카드의 데미지 증가)
        OnExecuted  // 실제로 실행될 때 (예: 내가 3번째 순서라면 데미지 증가)
    }

    public TriggerTiming timing;

    // 효과 발동 로직 (selfInstance: 발동 주체 카드, owner: 행동을 사용하는 유닛, myIndex: 큐에서의 위치)
    public abstract void ApplyEffect(ActionInstance selfInstance, Unit owner, int myIndex);
}