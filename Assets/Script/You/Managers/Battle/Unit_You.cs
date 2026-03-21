using UnityEngine;
using System;

public abstract class Unit_You : MonoBehaviour
{
    [Header("Stats")]
    public string unitName;
    public int maxHP;
    public int currentHP;
    public int damage;
    public int speed;
    public bool IsDead => currentHP <= 0;

    // 데미지를 입었을 때 UI 등을 갱신하기 위한 이벤트
    //public event Action OnHPChanged;
    //public event Action OnDead;

    protected virtual void Awake()
    {
        currentHP = maxHP;
    }

    public virtual void TakeDamage(int dmg)
    {
        if (IsDead) return;

        currentHP = Mathf.Max(0, currentHP - dmg);
        //OnHPChanged?.Invoke();

        Debug.Log($"{unitName}이(가) {dmg}의 데미지를 입었습니다. 남은 HP: {currentHP}");

        if (IsDead)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        //OnDead?.Invoke();
        Debug.Log($"{unitName}이(가) 사망했습니다.");
    }

    // 추후 스킬이나 특수 행동 확장을 위한 가상 메서드
    public abstract void ExecuteTurn();
}