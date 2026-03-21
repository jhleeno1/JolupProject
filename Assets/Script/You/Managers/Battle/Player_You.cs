using UnityEngine;

public class Player_You : Unit_You
{
    public bool isDefending = false;

    public override void ExecuteTurn()
    {
        isDefending = false; // 턴 시작 시 방어 해제
        Debug.Log("플레이어의 턴! 행동을 선택하세요 (공격/방어)");
    }

    public override void TakeDamage(int dmg)
    {
        if (isDefending)
        {
            dmg /= 2; // 방어 중이면 데미지 절반
            Debug.Log($"{unitName}이(가) 방어하여 데미지가 감소했습니다!");
        }
        base.TakeDamage(dmg);
    }
}