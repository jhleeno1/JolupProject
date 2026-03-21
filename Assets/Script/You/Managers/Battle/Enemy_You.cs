using UnityEngine;

public class Enemy_You : Unit_You
{
    // ✅ 부모(Unit)에게 IsDead가 있으므로, 반대 개념인 IsAlive를 쉽게 만들 수 있습니다.
    // (PoisonStageEffectSO에서 이 IsAlive를 사용합니다)
    public bool IsAlive => !IsDead;

    // ✅ 부모의 Die()를 덮어써서(Override), 죽었을 때 오브젝트가 파괴되도록 살을 붙여줍니다.
    protected override void Die()
    {
        base.Die(); // 부모(Unit)의 Die()를 먼저 실행해서 로그와 이벤트를 발생시킵니다.
        Destroy(gameObject); // 그리고 화면에서 적을 삭제합니다.
    }

    // 팀원분이 만들어둔 추상 메서드 구현
    public override void ExecuteTurn()
    {
        Debug.Log($"{unitName}의 턴입니다. 공격을 준비합니다.");
    }
    
    // ❌ currentHP 변수 선언 삭제! (부모 것을 그대로 씀)
    // ❌ TakeDamage 함수 삭제! (부모 것을 그대로 씀)
}