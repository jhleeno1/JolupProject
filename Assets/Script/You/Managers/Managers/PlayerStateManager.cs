using UnityEngine;

public class PlayerStateManager : MonoBehaviour
{
    public int CurrentHP { get; private set; }
    public int MaxHP = 100;
    // TODO: 버프, 스탯 등 추가

    private void Start()
    {
        CurrentHP = MaxHP; // 게임 시작 시 1회만 초기화
    }

    public void TakeDamage(int amount)
    {
        CurrentHP -= amount;
        Debug.Log($"플레이어 체력: {CurrentHP}/{MaxHP}");
        if (CurrentHP <= 0) Die();
    }

    private void Die() { /* 게임 오버 로직 */ }
}