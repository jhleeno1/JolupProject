using UnityEngine;

[CreateAssetMenu(fileName = "BattleStageNode", menuName = "ScriptableData/Stage/Battle Stage Node")]
public class BattleStageNodeDefinition : StageNodeDefinition
{
    [Header("Battle")]
    [SerializeField] private UnitData enemyData;

    public override UnitData ResolveEnemyData(IStageExecutionContext executionContext)
    {
        if (enemyData != null)
            return enemyData;

        IStageBattleEnemyProvider enemyProvider = executionContext.GetService<IStageBattleEnemyProvider>();
        if (enemyProvider == null)
            return null;

        return NodeType == StageNodeType.Boss
            ? enemyProvider.DefaultBossEnemyData
            : enemyProvider.DefaultBattleEnemyData;
    }
}
