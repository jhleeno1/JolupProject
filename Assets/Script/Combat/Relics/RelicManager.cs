using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어가 보유한 유물을 관리하고, 게임 내 다양한 시점의 이벤트를 구독하여 유물 효과를 발동시킵니다.
/// </summary>
public class RelicManager : Singleton<RelicManager>
{
    [Header("보유 중인 유물")]
    public List<Relic> ownedRelics = new List<Relic>();

    [Header("전체 유물 DB (참고용)")]
    public List<Relic> allRelicsDB = new List<Relic>();

    // 유물 효과에서 활용하기 위한 턴 수 기록
    private int currentTurnCount = 0;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        SubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    /// <summary>
    /// 각 매니저의 이벤트를 구독하여 트리거 타이밍을 잡습니다.
    /// </summary>
    private void SubscribeEvents()
    {
        if (MapManager.Instance != null)
            MapManager.Instance.OnNodeEntered += HandleNodeEntered;

        if (StageManager.Instance != null)
            StageManager.Instance.OnStageFinished += HandleStageFinished;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStarted += HandleBattleStarted;
            BattleManager.Instance.OnTurnStarted += HandleTurnStarted;
            BattleManager.Instance.OnTurnEnded += HandleTurnEnded;
            BattleManager.Instance.OnUnitDied += HandleUnitDied;
            BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
            BattleManager.Instance.OnActionExecuted += HandleActionExecuted;
        }
    }

    private void UnsubscribeEvents()
    {
        if (MapManager.Instance != null)
            MapManager.Instance.OnNodeEntered -= HandleNodeEntered;

        if (StageManager.Instance != null)
            StageManager.Instance.OnStageFinished -= HandleStageFinished;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStarted -= HandleBattleStarted;
            BattleManager.Instance.OnTurnStarted -= HandleTurnStarted;
            BattleManager.Instance.OnTurnEnded -= HandleTurnEnded;
            BattleManager.Instance.OnUnitDied -= HandleUnitDied;
            BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
            BattleManager.Instance.OnActionExecuted -= HandleActionExecuted;
        }
    }

    /// <summary>
    /// 유물을 획득할 때 호출합니다.
    /// </summary>
    public void AddRelic(Relic newRelic)
    {
        if (!ownedRelics.Contains(newRelic))
        {
            ownedRelics.Add(newRelic);
            Debug.Log($"[RelicManager] 유물 획득: {newRelic.relicName} - {newRelic.description}");
            
            // 획득 시 즉시 발동해야 하는 효과 처리 (예: 최대 체력 +10 증가 등)
            TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnEquip);
        }
    }

    /// <summary>
    /// 보유한 모든 유물 중, 특정 시점(Timing)에 해당하는 효과들을 찾아 발동합니다.
    /// </summary>
    public void TriggerRelicEffects(RelicEffect.RelicTriggerTiming timing, params object[] args)
    {
        foreach (var relic in ownedRelics)
        {
            if (relic.effects == null) continue;

            foreach (var effect in relic.effects)
            {
                if (effect != null && effect.timing == timing)
                {
                    effect.ApplyEffect(relic, args);
                }
            }
        }
    }

    // ==========================================
    // 이벤트 핸들러 (트리거 발생기)
    // ==========================================

    private void HandleNodeEntered()
    {
        TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnNodeEntered);
    }

    private void HandleStageFinished()
    {
        TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnStageFinished);
    }

    private void HandleBattleStarted()
    {
        currentTurnCount = 0; // 전투마다 턴 수 초기화
        TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnBattleStarted);
    }

    private void HandleTurnStarted(Unit activeUnit)
    {
        // 아군 턴을 기준으로 진행 턴 카운트를 증가시킵니다.
        if (activeUnit.unitType == Unit.UnitType.Ally) currentTurnCount++;
        
        // 턴 수 정보를 args로 넘겨주어 "첫 번째 턴"이나 "3번째 턴 마다" 같은 판별을 할 수 있게 함
        TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnTurnStarted, activeUnit, currentTurnCount);
    }

    private void HandleTurnEnded(Unit activeUnit) => TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnTurnEnded, activeUnit);
    private void HandleUnitDied(Unit deadUnit) => TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnUnitDied, deadUnit);
    private void HandleBattleEnded(bool hasAlly, bool hasEnemy) => TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnBattleEnded, hasAlly, hasEnemy);

    private void HandleActionExecuted(Unit attacker, Unit target, ActionInstance action)
    {
        TriggerRelicEffects(RelicEffect.RelicTriggerTiming.OnActionExecuted, attacker, target, action);
    }
}
