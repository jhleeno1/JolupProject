using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageBattleFlowManager : IStageBattleExecutor
{
    private readonly IStageExecutionContext executionContext;
    private readonly System.Func<BattleManager> resolveBattleManager;
    private readonly System.Action<string> updateDebugText;
    private readonly System.Action completeCurrentNode;

    public StageBattleFlowManager(
        IStageExecutionContext executionContext,
        System.Func<BattleManager> resolveBattleManager,
        System.Action<string> updateDebugText,
        System.Action completeCurrentNode)
    {
        this.executionContext = executionContext;
        this.resolveBattleManager = resolveBattleManager;
        this.updateDebugText = updateDebugText;
        this.completeCurrentNode = completeCurrentNode;
    }

    public IEnumerator ExecuteBattleNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        BattleManager battleManager = resolveBattleManager();
        if (battleManager == null)
        {
            Debug.LogWarning("[StageManager] BattleManager instance was not found.");
            completeCurrentNode();
            yield break;
        }

        UnitData enemyData = nodeDefinition.ResolveEnemyData(executionContext);
        if (enemyData == null)
        {
            Debug.LogWarning($"[StageManager] Enemy data is missing for node [{nodeDefinition.DisplayName}].");
            completeCurrentNode();
            yield break;
        }

        ResetAlliesForNextBattle();
        PrepareAlliesForBattleStart();
        updateDebugText($"Stage {nodeData.StageNumber} - {nodeDefinition.DisplayName}");
        battleManager.ChangeEnemy(enemyData, restartBattle: true);
    }

    public void FullHealLivingAllies()
    {
        foreach (Unit ally in GetAliveAllies())
            ally.FullHeal();
    }

    public void ResetAlliesForNextBattle()
    {
        BattleManager battleManager = resolveBattleManager();
        if (battleManager == null || battleManager.field == null || battleManager.field.allies == null)
            return;

        foreach (Unit ally in battleManager.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ResetCombatStateForNewBattle();
        }
    }

    public void PrepareAlliesForBattleStart()
    {
        BattleManager battleManager = resolveBattleManager();
        if (battleManager == null || battleManager.field == null || battleManager.field.allies == null)
            return;

        foreach (Unit ally in battleManager.field.allies)
        {
            if (ally != null && !ally.isDead)
                ally.ApplyPendingBattleStartEffects();
        }
    }

    public List<Unit> GetAliveAllies()
    {
        List<Unit> allies = new List<Unit>();
        BattleManager battleManager = resolveBattleManager();
        if (battleManager == null || battleManager.field == null || battleManager.field.allies == null)
            return allies;

        foreach (Unit ally in battleManager.field.allies)
        {
            if (ally != null && !ally.isDead)
                allies.Add(ally);
        }

        return allies;
    }
}
