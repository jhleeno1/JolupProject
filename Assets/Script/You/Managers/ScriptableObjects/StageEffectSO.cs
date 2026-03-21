using System.Collections.Generic;
using UnityEngine;

// 새로운 환경 효과를 만들 때는 이 클래스를 상속받아 구현합니다. (OCP 준수)
public abstract class StageEffectSO : ScriptableObject
{
    public abstract void ApplyEffect(PlayerStateManager player, List<Enemy_You> activeEnemies);
}