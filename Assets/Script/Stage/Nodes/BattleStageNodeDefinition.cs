using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "BattleStageNode", menuName = "ScriptableData/Stage/Battle Stage Node")]
public class BattleStageNodeDefinition : StageNodeDefinition
{
    [Header("Battle")]
    [SerializeField] private UnitData enemyData;
    [SerializeField] private List<MapSpecialEffect> mapSpecialEffects = new List<MapSpecialEffect>();

    public IReadOnlyList<MapSpecialEffect> MapSpecialEffects => mapSpecialEffects;

    public override UnitData ResolveEnemyData(StageManager stageManager)
    {
        if (enemyData != null)
            return enemyData;

        return NodeType == StageNodeType.Boss
            ? stageManager.DefaultBossEnemyData
            : stageManager.DefaultBattleEnemyData;
    }
}
