using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PoisonSwampEffect", menuName = "StageEffects/Poison Swamp")]
public class PoisonStageEffectSO : StageEffectSO
{
    [SerializeField] private int poisonDamage = 5;

    public override void ApplyEffect(PlayerStateManager player, List<Enemy_You> activeEnemies)
    {
        Debug.Log($"[환경 효과] 독늪: 플레이어와 모든 적에게 {poisonDamage}의 독 피해를 줍니다.");
        
        // 플레이어 피해 적용
        if (player != null) player.TakeDamage(poisonDamage);

        // 살아있는 적들에게 피해 적용
        foreach (var enemy in activeEnemies)
        {
            if (enemy != null && enemy.IsAlive)
            {
                enemy.TakeDamage(poisonDamage);
            }
        }
    }
}