using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 노드의 실행과 전투용 파티 상태 처리를 담당하는 실행기입니다.
/// </summary>
public class StageBattleExecutor : IStageBattleExecutor
{
    /// <summary>
    /// 노드 정의가 전투 데이터를 해석할 때 사용하는 실행 문맥입니다.
    /// </summary>
    private readonly IStageExecutionContext executionContext;

    /// <summary>
    /// 현재 전투 매니저 인스턴스를 반환하는 함수입니다.
    /// </summary>
    private readonly System.Func<BattleManager> resolveBattleManager;

    /// <summary>
    /// 스테이지 진행 메시지를 갱신하는 함수입니다.
    /// </summary>
    private readonly System.Action<string> updateDebugText;

    /// <summary>
    /// 현재 노드 완료를 요청하는 함수입니다.
    /// </summary>
    private readonly System.Action completeCurrentNode;

    /// <summary>
    /// 전투 실행에 필요한 외부 접근 함수를 주입받아 실행기를 생성합니다.
    /// </summary>
    public StageBattleExecutor(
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

    /// <summary>
    /// 전투 노드의 적 데이터를 해석하고 전투 시작 흐름을 실행합니다.
    /// </summary>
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

    /// <summary>
    /// 생존 중인 아군을 모두 회복합니다.
    /// </summary>
    public void FullHealLivingAllies()
    {
        foreach (Unit ally in GetAliveAllies())
            ally.FullHeal();
    }

    /// <summary>
    /// 다음 전투 시작 전에 생존 아군의 전투 상태를 초기화합니다.
    /// </summary>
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

    /// <summary>
    /// 전투 시작 시점에 적용할 아군 대기 효과를 처리합니다.
    /// </summary>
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

    /// <summary>
    /// 현재 전투 필드에서 생존 중인 아군 목록을 반환합니다.
    /// </summary>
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
