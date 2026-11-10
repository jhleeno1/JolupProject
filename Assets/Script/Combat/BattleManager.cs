using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BattleManager : Singleton<BattleManager>
{
    #region Singleton & Lifecycle

    protected override void Awake()
    {
        base.Awake();
    }
    #endregion

    #region Data & Setup
    [Header("유닛 스폰 설정")]
    public GameObject unitPrefab;
    public Transform allyPosition;
    public Transform enemyPosition;
    [SerializeField] private CombatRuleSet combatRuleSet;

    /// <summary>
    /// 현재 전투에서 사용하는 규칙 세트를 반환합니다.
    /// 씬에 규칙 세트가 지정된 경우 해당 세트를 사용하고, 기본 전투는 런타임 기본 규칙으로 진행합니다.
    /// </summary>
    public CombatRuleSet Rules => combatRuleSet != null ? combatRuleSet : CombatRuleSet.Default;

    /// <summary>현재 전투에서 사용 중인 적 유닛 데이터 (ChangeEnemy로 설정됨)</summary>
    private UnitData currentEnemyData;

    // 외부에서 특정 조건(예: 게임 시작 시)에 호출하여 플레이어를 소환합니다.
    public void SpawnAlly(UnitData data)
    {
        if (data == null)
        {
            Debug.LogWarning("[BattleManager] 아군 유닛 데이터가 null이어서 소환할 수 없습니다!");
            return;
        }

        Vector3 pos = allyPosition != null ? allyPosition.position : Vector3.zero;
        GameObject allyObj = unitPrefab != null ? Instantiate(unitPrefab, pos, Quaternion.identity) : new GameObject("Ally_" + data.unitName);
        allyObj.name = "Ally_" + data.unitName;
        
        Unit_Player ally = allyObj.GetComponent<Unit_Player>();
        if (ally == null)
        {
            Unit existing = allyObj.GetComponent<Unit>();
            if (existing != null) Destroy(existing);
            ally = allyObj.AddComponent<Unit_Player>();
        }
        
        ally.Init(data);
        ally.OnDied += HandleUnitDied;
        field.allies.Add(ally);

        Debug.Log($"[BattleManager] 플레이어 유닛 [{data.unitName}] 소환 완료.");
    }

    // 적 생성
    private void SpawnEnemy(UnitData data)
    {
        Vector3 pos = enemyPosition != null ? enemyPosition.position : Vector3.zero;
        GameObject enemyObj = unitPrefab != null ? Instantiate(unitPrefab, pos, Quaternion.identity) : new GameObject("Enemy_" + data.unitName);
        enemyObj.name = "Enemy_" + data.unitName;
        
        Unit_Enemy enemy = enemyObj.GetComponent<Unit_Enemy>();
        if (enemy == null)
        {
            Unit existing = enemyObj.GetComponent<Unit>();
            if (existing != null) Destroy(existing);
            enemy = enemyObj.AddComponent<Unit_Enemy>();
        }
        
        enemy.Init(data);
        enemy.OnDied += HandleUnitDied;
        field.enemies.Add(enemy);
    }

    // 새로운 적 유닛으로 변경하는 메서드
    public void ChangeEnemy(UnitData newEnemyData, bool restartBattle = false)
    {
        if (newEnemyData == null)
        {
            Debug.LogWarning("변경할 적 유닛 데이터가 없습니다!");
            return;
        }

        // 기존 적 유닛 파괴 및 리스트 초기화
        ClearEnemies();

        // 새로운 적 데이터 설정
        currentEnemyData = newEnemyData;

        // 새로운 적 스폰
        SpawnEnemy(currentEnemyData);

        Debug.Log($"적 유닛이 [{currentEnemyData.unitName}](으)로 변경되었습니다.");
        UpdateDebugText($"Enemy changed to [{currentEnemyData.unitName}]");

        // 전투 재시작 옵션이 활성화된 경우
        if (restartBattle)
        {
            StopAllCoroutines(); // 진행 중이던 기존 전투 코루틴 정지
            StartCoroutine(BattleLoop());
        }
    }

    /// <summary>
    /// 전투 상태를 완전히 정리합니다. 로비 복귀 시 호출됩니다.
    /// 모든 유닛 파괴, 코루틴 중지, 필드 초기화를 수행합니다.
    /// </summary>
    public void CleanupBattle()
    {
        Debug.Log("[BattleManager] 전투 정리를 시작합니다...");
        ClearBattleField(clearAllies: true);
        Debug.Log("[BattleManager] 전투 정리 완료.");
    }

    /// <summary>
    /// 진행 중인 전투 코루틴과 플레이어 입력 대기 상태를 정리합니다.
    /// </summary>
    public void StopBattleLoop()
    {
        StopAllCoroutines();
        currentTurnState = TurnState.None;
        isPlayerActionConfirmed = false;
        OnPlayerActionCompleted?.Invoke();
    }

    /// <summary>
    /// 현재 전투 필드의 적 유닛과 적 데이터 참조를 정리합니다.
    /// </summary>
    public void ClearEnemies()
    {
        foreach (Unit enemy in field.enemies)
        {
            if (enemy == null) continue;
            enemy.OnDied -= HandleUnitDied;
            if (enemy.gameObject != null)
                Destroy(enemy.gameObject);
        }

        field.enemies.Clear();
        currentEnemyData = null;
    }

    /// <summary>
    /// 현재 전투 필드의 아군 유닛을 정리합니다.
    /// </summary>
    public void ClearAllies()
    {
        foreach (Unit ally in field.allies)
        {
            if (ally == null) continue;
            ally.OnDied -= HandleUnitDied;
            if (ally.gameObject != null)
                Destroy(ally.gameObject);
        }

        field.allies.Clear();
    }

    /// <summary>
    /// 전투 루프와 필드 유닛을 정리하고 전투 보상 기록을 초기화합니다.
    /// </summary>
    public void ClearBattleField(bool clearAllies)
    {
        StopBattleLoop();
        ClearEnemies();
        awardedGoldUnitIds.Clear();

        if (clearAllies)
            ClearAllies();
    }
    #endregion

    #region Events & Logging
    /// <summary>턴이 시작되었을 때 발생. 매개변수: 턴을 시작한 유닛(activeUnit)</summary>
    public event System.Action<Unit> OnTurnStarted;

    /// <summary>턴이 종료되었을 때 발생. 매개변수: 턴을 종료한 유닛(activeUnit)</summary>
    public event System.Action<Unit> OnTurnEnded;

    /// <summary>타겟이 지정되었을 때 발생. 매개변수: 지정된 타겟 유닛(targetUnit)</summary>
    public event System.Action<Unit> OnTargetSelected;

    /// <summary>유닛이 사망했을 때 발생. 매개변수: 사망한 유닛(deadUnit)</summary>
    public event System.Action<Unit> OnUnitDied;

    /// <summary>전투가 종료되었을 때 발생. 매개변수: (bool 승리 여부, bool 패배 여부)</summary>
    public event System.Action<bool, bool> OnBattleEnded;

    // 유물 및 각종 시스템 트리거를 위한 이벤트 추가
    /// <summary>전투가 최초 시작될 때 발생.</summary>
    public event System.Action OnBattleStarted; 
    
    /// <summary>하나의 공격 행동이 공방 처리를 완료했을 때 발생. 매개변수: 턴의 주체 유닛(activeUnit), 타겟 유닛(targetUnit), 실행된 공격 행동 데이터(ActionInstance)</summary>
    public event System.Action<Unit, Unit, ActionInstance> OnActionExecuted;

    // 외부(UI 등)와의 연동을 위한 이벤트
    /// <summary>전투 로그 메세지가 갱신될 때 발생. 매개변수: 출력할 메세지 내용(message)</summary>
    public event System.Action<string> OnCombatLogUpdated;

    /// <summary>플레이어의 행동 장착 입력을 대기할 때 발생. 매개변수: 플레이어 유닛(playerUnit), 적 유닛(enemyUnit), 플레이어가 공격하는 턴인지 여부(isAttackTurn)</summary>
    public event System.Action<Unit, Unit, bool> OnPlayerActionRequest;

    /// <summary>플레이어의 행동 장착 완료처리가 되었을 때 발생</summary>
    public event System.Action OnPlayerActionCompleted;

    public void UpdateDebugText(string message)
    {
        OnCombatLogUpdated?.Invoke(message);
    }

    private void HandleUnitDied(Unit deadUnit)
    {
        if (deadUnit == null)
        {
            Debug.LogWarning("[BattleManager] HandleUnitDied was called with a null unit.");
            return;
        }
        UpdateDebugText($"상황 발생: [{deadUnit.unitName}] 사망!");
        if (deadUnit.unitType == Unit.UnitType.Enemy)
        {
            Debug.Log($"[BattleManager] Enemy [{deadUnit.unitName}] died. Evaluating gold reward.");
            AwardGold(deadUnit);
        }
        OnUnitDied?.Invoke(deadUnit);
    }

    private void AwardGold(Unit deadUnit)
    {
        if (deadUnit.unitData == null)
        {
            Debug.LogWarning($"[BattleManager] Skipping gold award for [{deadUnit.unitName}] because UnitData is missing.");
            return;
        }

        if (deadUnit.unitData.goldReward <= 0)
        {
            Debug.Log($"[BattleManager] Skipping gold award for [{deadUnit.unitName}] because goldReward is {deadUnit.unitData.goldReward}.");
            return;
        }

        int unitId = deadUnit.GetInstanceID();
        if (awardedGoldUnitIds.Contains(unitId))
            return;

        RunEconomyManager.Instance.AddGold(deadUnit.unitData.goldReward);
        awardedGoldUnitIds.Add(unitId);
        Debug.Log($"[BattleManager] Awarded {deadUnit.unitData.goldReward} gold from [{deadUnit.unitName}].");
        UpdateDebugText($"Gained {deadUnit.unitData.goldReward} gold. Current gold: {RunEconomyManager.Instance.CurrentGold}");
    }
    #endregion

    #region Battle Logic
    public enum TurnState
    {
        None,
        PlayerTurn,
        EnemyTurn
    }

    public BattleField field = new BattleField();
    private readonly HashSet<int> awardedGoldUnitIds = new HashSet<int>();
    
    // 현재 누구의 턴인지 관리하는 전역 변수
    public TurnState currentTurnState = TurnState.None;
    private bool isPlayerActionConfirmed = false;
    private Unit pendingPlayerActionUnit;
    private Unit pendingPlayerEnemyUnit;
    private bool pendingPlayerActionIsAttackTurn;

    // 비주얼 재생 전담 매니저 (인스펙터에서 할당)
    [SerializeField] private BattleVisualManager battleVisualManager;

    /// <summary>
    /// 외부(UI 등)에서 BattleVisualManager의 이벤트에 접근할 때 사용합니다.
    /// </summary>
    public BattleVisualManager VisualManager => battleVisualManager;

    // 전투 진행이 가능한 상태인지(아군과 적군이 모두 존재하는지) 확인하는 함수
    private bool CanProceedBattle()
    {
        List<Unit> aliveUnits = field.GetAllAliveUnits();
        bool hasAlly = aliveUnits.Exists(u => field.allies.Contains(u));
        bool hasEnemy = aliveUnits.Exists(u => field.enemies.Contains(u));
        return hasAlly && hasEnemy;
    }

    IEnumerator BattleLoop()
    {
        Debug.Log("===== 전투 시작 =====");
        // 전투 시작 이벤트 발생
        OnBattleStarted?.Invoke();

        while (true)
        {
            // 진행 가능한 상태가 아니라면 외부에서 개입(적 스폰 등)이 있을 때까지 대기
            if (!CanProceedBattle())
            {
                List<Unit> currentAlive = field.GetAllAliveUnits();
                bool allyAlive = currentAlive.Exists(u => field.allies.Contains(u));
                bool enemyAlive = currentAlive.Exists(u => field.enemies.Contains(u));

                if (allyAlive && !enemyAlive)
                {
                    Debug.Log("적 전멸! 전투 승리!");
                    AwardPendingEnemyGold();
                    OnBattleEnded?.Invoke(true, false);
                    if (StageManager.Instance != null) StageManager.Instance.StageClear();
                    break; // 승리했으므로 기존 루프 탈출 (StageManager가 나중에 새 루프를 시작해줌)
                }
                else if (!allyAlive && enemyAlive)
                {
                    Debug.Log("아군 전멸! 전투 패배!");
                    OnBattleEnded?.Invoke(false, true);
                    if (StageManager.Instance != null) StageManager.Instance.GameOver();
                    break; // 패배로 루프 탈출
                }
                
                // 승패가 결정되지 않은 예외 상황에서만 대기
                yield break;
            }

            List<Unit> aliveUnits = field.GetAllAliveUnits();

            // 1. 속도에 따라 먼저 행동할 유닛 정렬 (내림차순)
            aliveUnits.Sort((a, b) => b.speed.CompareTo(a.speed));

            foreach (Unit activeUnit in aliveUnits)
            {
                if (activeUnit.isDead) continue;

                // 현재 턴 상태 갱신
                currentTurnState = activeUnit.unitType == Unit.UnitType.Ally ? TurnState.PlayerTurn : TurnState.EnemyTurn;

                Debug.Log($"\n--- [{activeUnit.unitName}]의 턴 ---");
                activeUnit.StartTurn();
                Debug.Log($"턴 시작 상태: {activeUnit.Status}");
                UpdateDebugText($"[{activeUnit.unitName}] Turn Started");

                // 비주얼: 액티브 유닛 Idle 상태로 설정
                if (battleVisualManager != null)
                    battleVisualManager.SetUnitIdle(activeUnit);

                // 턴 시작 이벤트 발생 -> 유닛들이 구독하여 자신의 공격 행동 리스트를 채움
                OnTurnStarted?.Invoke(activeUnit);

                // 2. 타겟 설정 (간단히 살아있는 반대 진영 첫 번째 유닛)
                Unit target = GetTarget();
                if (target == null) 
                {
                    OnTurnEnded?.Invoke(activeUnit);
                    continue;
                }

                Debug.Log($"타겟 설정: {target.unitName} {target.Status}");
                UpdateDebugText($"[{activeUnit.unitName}] targets [{target.unitName}]");
                target.isDefending = true;

                // 타겟 지정 이벤트 발생 -> 타겟 유닛이 방어 행동 리스트를 채움
                OnTargetSelected?.Invoke(target);

                // UI 생성, 버튼 이벤트 등록 및 사용자 입력을 대기하는 로직을 분리된 코루틴으로 위임
                yield return WaitForPlayerAction(activeUnit, target);

                // ======================================
                // [핵심] 비주얼 모드 진입 → 로직 실행 → 비주얼 재생
                // ======================================
                // 로직 실행 전에 UI에 비주얼 모드 진입을 알림
                // (OnStatusChanged로 UI가 최종값으로 점프하는 것을 방지)
                if (battleVisualManager != null)
                    battleVisualManager.NotifyVisualsStarting();

                TurnResult result = ExecuteTurnLogic(activeUnit, target);

                // 비주얼 순차 재생 (코루틴) — 끝에서 OnVisualsEnded 자동 발행
                if (battleVisualManager != null)
                    yield return battleVisualManager.PlayTurnVisuals(result);

                // 턴 종료 처리
                if (target != null) target.isDefending = false;

                // 비주얼: 턴 종료 후 Idle 복귀
                if (battleVisualManager != null)
                {
                    battleVisualManager.SetUnitIdle(activeUnit);
                    battleVisualManager.SetUnitIdle(target);
                }

                Debug.Log($"--- [{activeUnit.unitName}] 턴 종료 --- {activeUnit.Status}\n");
                UpdateDebugText($"[{activeUnit.unitName}] Turn Ended");
                OnTurnEnded?.Invoke(activeUnit);
                yield return null;
            }

            if (CanProceedBattle())
            {
                List<Unit> refreshedUnits = field.GetAllAliveUnits();
                Rules.TurnResourceRule.ApplyAllTurnsEndedResources(refreshedUnits);
            }
        }
    }

    #region Turn Logic (void — 즉시 실행, yield 없음)

    /// <summary>
    /// 턴의 모든 공방 로직을 즉시(void) 실행하여 TurnResult에 기록합니다.
    /// yield가 없으므로 턴 중간에 외부 간섭이 발생하지 않습니다.
    /// On~ 이벤트(TriggerAttack, TriggerDefend 등)는 내부 로직 효과 발동을 위해 이 단계에서 호출됩니다.
    /// </summary>
    TurnResult ExecuteTurnLogic(Unit activeUnit, Unit target)
    {
        TurnResult result = new TurnResult();
        result.activeUnit = activeUnit;
        result.targetUnit = target;

        // 각 VisualEvent 생성 직후 호출하여 해당 시점의 유닛 상태를 스냅샷으로 기록
        void SnapshotUnits(VisualEvent evt)
        {
            if (activeUnit != null)
            {
                evt.sourceHp = activeUnit.currentHp;
                evt.sourceFatigue = activeUnit.currentFatigue;
                evt.sourceFlow = activeUnit.currentFlow;
                evt.sourceShield = activeUnit.currentShield;
            }
            if (target != null)
            {
                evt.targetHp = target.currentHp;
                evt.targetFatigue = target.currentFatigue;
                evt.targetFlow = target.currentFlow;
                evt.targetShield = target.currentShield;
            }
        }

        int actionIndex = 0;
        CombatRuleSet rules = Rules;

        string GetActionDebugName(ActionInstance actionInstance)
        {
            if (actionInstance == null || actionInstance.baseAction == null)
                return "행동 없음";

            if (!string.IsNullOrWhiteSpace(actionInstance.baseAction.actionName))
                return actionInstance.baseAction.actionName;

            return actionInstance.baseAction.name;
        }

        string GetUnitDebugStats(Unit unit)
        {
            if (unit == null)
                return "유닛 없음";

            return $"{unit.unitName} HP {unit.currentHp}/{unit.maxHp}, 피로도 {unit.currentFatigue}/{unit.maxFatigue}, FLOW {Mathf.Max(0, unit.currentFlow)}";
        }

        // 턴 종료 시점에 다시 전달할 행동별 효과 문맥 목록입니다.
        List<ActionEffectContext> turnFinishedEffectContexts = new List<ActionEffectContext>();

        // 단일 행동의 액션 이펙트를 지정된 발동 시점에 맞춰 실행합니다.
        void TriggerActionEffectTiming(ActionEffect.TriggerTiming timing, Unit owner, Unit opponent, ActionInstance selfAction, ActionInstance opposingAction)
        {
            if (selfAction == null)
                return;

            ActionEffectContext context = new ActionEffectContext
            {
                timing = timing,
                owner = owner,
                opponent = opponent,
                selfAction = selfAction,
                opposingAction = opposingAction,
                actionIndex = actionIndex,
                turnResult = result
            };

            selfAction.TriggerEffects(timing, context);
        }

        // 같은 공방 순서에 참여한 공격 행동과 방어 행동의 액션 이펙트를 동일한 방식으로 실행합니다.
        void TriggerActionPairEffectTiming(ActionEffect.TriggerTiming timing, ActionInstance attackAction, ActionInstance defenseAction)
        {
            TriggerActionEffectTiming(timing, activeUnit, target, attackAction, defenseAction);
            TriggerActionEffectTiming(timing, target, activeUnit, defenseAction, attackAction);
        }

        // 턴 종료 시점 효과 실행을 위해 현재 행동 문맥을 저장합니다.
        void RegisterTurnFinishedContext(Unit owner, Unit opponent, ActionInstance selfAction, ActionInstance opposingAction)
        {
            if (selfAction == null)
                return;

            turnFinishedEffectContexts.Add(new ActionEffectContext
            {
                timing = ActionEffect.TriggerTiming.OnTurnFinished,
                owner = owner,
                opponent = opponent,
                selfAction = selfAction,
                opposingAction = opposingAction,
                actionIndex = actionIndex,
                turnResult = result
            });
        }

        // 예정된 공격 행동 목록 순차적 실행
        while (actionIndex < activeUnit.plannedAttackActions.Count)
        {
            if (target.isDead)
            {
                Debug.Log($"타겟이 사망하여 턴을 종료합니다. {activeUnit.Status}");
                var evtDead = new VisualEvent(VisualEventType.TargetDead,
                    $"[{target.unitName}] is Dead! Turn Ends.")
                {
                    sourceUnit = activeUnit,
                    targetUnit = target
                };
                SnapshotUnits(evtDead);
                result.events.Add(evtDead);
                break;
            }

            ActionInstance atkInstance = activeUnit.plannedAttackActions[actionIndex];
            int attackUseIndex = actionIndex + 1;
            int attackUseCost = rules.ActionUseCostRule.CalculateUseCost(atkInstance, activeUnit, attackUseIndex);
            int attackerHpBefore = activeUnit.currentHp;
            int attackerFatigueBefore = activeUnit.currentFatigue;
            int attackerFlowBefore = activeUnit.currentFlow;
            int targetHpBefore = target.currentHp;
            int targetFatigueBefore = target.currentFatigue;
            int targetFlowBefore = target.currentFlow;
            
            // 피로도 체크
            if (activeUnit.currentFatigue < attackUseCost)
            {
                Debug.Log($"피로도가 부족하여 더 이상 행동할 수 없습니다. {activeUnit.Status}");
                var evtExhausted = new VisualEvent(VisualEventType.FatigueExhausted,
                    $"[{activeUnit.unitName}] is exhausted! Turn Ends.")
                {
                    sourceUnit = activeUnit
                };
                SnapshotUnits(evtExhausted);
                result.events.Add(evtExhausted);
                break;
            }

            TriggerActionEffectTiming(ActionEffect.TriggerTiming.OnActionPrepared, activeUnit, target, atkInstance, null);

            // 실행 시점 효과 발동
            TriggerActionEffectTiming(ActionEffect.TriggerTiming.OnActionStarted, activeUnit, target, atkInstance, null);
            atkInstance.TriggerOnExecuted(activeUnit, actionIndex);
            atkInstance.isExecuted = true;
            atkInstance.lastUseCost = attackUseCost;
            activeUnit.SpendFatigue(attackUseCost);
            Debug.Log($"{activeUnit.unitName}의 공격 시도! (공격 값: {atkInstance.currentValue}, 소모 피로도: {attackUseCost}) {activeUnit.Status}");
            // 내부 로직 이벤트 발생 (공격 시 발동되는 효과용)
            activeUnit.TriggerAttack();

            var evtAttack = new VisualEvent(VisualEventType.Attack,
                $"[{activeUnit.unitName}] Attacks! (Value: {atkInstance.currentValue})")
            {
                sourceUnit = activeUnit,
                targetUnit = target,
                actionInstance = atkInstance,
                value = atkInstance.currentValue
            };
            SnapshotUnits(evtAttack);
            result.events.Add(evtAttack);

            // 타겟의 수비 행동 가져오기
            ActionInstance defInstance = null;
            int defenseUseCost = 0;
            if (actionIndex < target.plannedDefenseActions.Count)
            {
                ActionInstance plannedDef = target.plannedDefenseActions[actionIndex];
                int defenseUseIndex = actionIndex + 1;
                defenseUseCost = rules.ActionUseCostRule.CalculateUseCost(plannedDef, target, defenseUseIndex);
                if (target.currentFatigue >= defenseUseCost)
                {
                    TriggerActionEffectTiming(ActionEffect.TriggerTiming.OnActionPrepared, target, activeUnit, plannedDef, atkInstance);
                    TriggerActionEffectTiming(ActionEffect.TriggerTiming.OnActionStarted, target, activeUnit, plannedDef, atkInstance);
                    plannedDef.TriggerOnExecuted(target, actionIndex); // 수비 행동 실행 시 효과 발동
                    plannedDef.isExecuted = true;
                    target.SpendFatigue(defenseUseCost);
                    plannedDef.lastUseCost = defenseUseCost;
                    defInstance = plannedDef;
                }
                else
                {
                    Debug.Log($"{target.unitName}은(는) 피로도가 부족하여 수비 행동을 할 수 없습니다! {target.Status}");
                }
            }

            // 공방 처리
            int defValue = 0;
            int flowBeforeCalculation = activeUnit.currentFlow;
            int flowDamage = 0;
            string flowFormula = "FLOW 손실 조건 미충족";
            if (defInstance != null && defInstance.baseAction.type == ActionType.Defend)
            {
                defValue = defInstance.currentValue;
                Debug.Log($"{target.unitName}의 수비! (수비 값: {defValue}, 소모 피로도: {defInstance.lastUseCost}) {target.Status}");
                // 내부 로직 이벤트 발생 (방어 시 발동되는 효과용)
                target.TriggerDefend();

                var evtDefend = new VisualEvent(VisualEventType.Defend,
                    $"[{target.unitName}] Defends! (Value: {defValue})")
                {
                    sourceUnit = target,
                    targetUnit = activeUnit,
                    actionInstance = defInstance,
                    value = defValue
                };
                SnapshotUnits(evtDefend);
                result.events.Add(evtDefend);
            }
            else if (defInstance == null && actionIndex >= target.plannedDefenseActions.Count)
            {
                Debug.Log($"{target.unitName}은(는) 수비 행동이 없습니다!");
                var evtNoDef = new VisualEvent(VisualEventType.NoDefense,
                    $"[{target.unitName}] has no defense left!")
                {
                    sourceUnit = target
                };
                SnapshotUnits(evtNoDef);
                result.events.Add(evtNoDef);
            }

            TriggerActionPairEffectTiming(ActionEffect.TriggerTiming.BeforeOpposedAction, atkInstance, defInstance);

            if (defInstance != null && defInstance.baseAction.type == ActionType.Defend)
                defValue = defInstance.currentValue;

            if (atkInstance.currentValue > defValue)
            {
                flowFormula = rules.FlowRule.GetDebugFormula(atkInstance.currentValue, defValue);
                // 공격 성공: 수비 값을 뺀 만큼 데미지 적용
                int finalDamage = atkInstance.currentValue - defValue;
                Debug.Log($"공격이 수비를 뚫었습니다! ({atkInstance.currentValue} > {defValue}) 예상 피해: {finalDamage}");
                bool shouldDealOpposedActionDamage = atkInstance.baseAction == null || atkInstance.baseAction.dealsOpposedActionDamage;
                if (shouldDealOpposedActionDamage)
                {
                    CombatEffectContext damageContext = new CombatEffectContext
                    {
                        timing = CombatEffectTiming.BeforeDamageApplied,
                        damageSourceType = DamageSourceType.OpposedAction,
                        sourceUnit = activeUnit,
                        targetUnit = target,
                        sourceAction = atkInstance,
                        targetAction = defInstance,
                        actionIndex = actionIndex,
                        damageAmount = finalDamage,
                        originalDamageAmount = finalDamage,
                        turnResult = result
                    };

                    target.TakeDamage(damageContext);

                    if (damageContext.damageAmount > 0 && !damageContext.isDamageCancelled)
                    {
                        var evtDmg = new VisualEvent(VisualEventType.DamageDealt,
                            $"Attack succeeds! [{target.unitName}] takes {damageContext.damageAmount} damage.")
                        {
                            sourceUnit = activeUnit,
                            targetUnit = target,
                            value = damageContext.damageAmount,
                            atkValue = atkInstance.currentValue,
                            defValue = defValue
                        };
                        SnapshotUnits(evtDmg);
                        result.events.Add(evtDmg);
                    }
                }
            }
            else if (defValue > atkInstance.currentValue)
            {
                var evtDefenseSucceeded = new VisualEvent(VisualEventType.DefenseSucceeded)
                {
                    sourceUnit = activeUnit,
                    targetUnit = target,
                    atkValue = atkInstance.currentValue,
                    defValue = defValue
                };
                SnapshotUnits(evtDefenseSucceeded);
                result.events.Add(evtDefenseSucceeded);

                // 수비 성공: 전투 규칙에 따라 공격자의 흐름 차감
                flowDamage = rules.FlowRule.CalculateFlowLoss(atkInstance.currentValue, defValue);
                flowFormula = rules.FlowRule.GetDebugFormula(atkInstance.currentValue, defValue);
                if (flowDamage > 0)
                {
                    activeUnit.currentFlow -= flowDamage;
                    Debug.Log($"수비 성공! 수비 값이 공격 값보다 높아 {activeUnit.unitName}의 흐름이 {flowDamage}만큼 차감되었습니다! {activeUnit.Status}");

                    var evtFlow = new VisualEvent(VisualEventType.FlowLost,
                        $"Defense succeeds! [{activeUnit.unitName}] loses {flowDamage} Flow.")
                    {
                        sourceUnit = activeUnit,
                        targetUnit = target,
                        value = flowDamage
                    };
                    SnapshotUnits(evtFlow);
                    result.events.Add(evtFlow);
                }
            }
            else
            {
                flowFormula = rules.FlowRule.GetDebugFormula(atkInstance.currentValue, defValue);
                // 무승부 (공격자는 이전에 실행된 공격 모션을 유지 중)
                // 내부 로직 이벤트 (무승부 시 방어 로직 효과)
                target.TriggerDefend();
                Debug.Log($"공격과 수비가 팽팽하게 맞섰습니다! ({atkInstance.currentValue} == {defValue}) 데미지 및 흐름 차감 없음.");

                var evtDraw = new VisualEvent(VisualEventType.Draw,
                    $"Draw! No damage or Flow lost.")
                {
                    sourceUnit = activeUnit,
                    targetUnit = target,
                    atkValue = atkInstance.currentValue,
                    defValue = defValue
                };
                SnapshotUnits(evtDraw);
                result.events.Add(evtDraw);
            }

            TriggerActionPairEffectTiming(ActionEffect.TriggerTiming.AfterOpposedAction, atkInstance, defInstance);

            // 액션 처리가 끝난 직후 이벤트 발생 (공격 후 발동되는 유물 등을 위함)
            OnActionExecuted?.Invoke(activeUnit, target, atkInstance);

            Debug.Log(
                "[공방 디버그]\n" +
                $"- 순서: {actionIndex + 1}\n" +
                $"- 공격자 이전: {activeUnit.unitName} HP {attackerHpBefore}/{activeUnit.maxHp}, 피로도 {attackerFatigueBefore}/{activeUnit.maxFatigue}, FLOW {Mathf.Max(0, attackerFlowBefore)}\n" +
                $"- 방어자 이전: {target.unitName} HP {targetHpBefore}/{target.maxHp}, 피로도 {targetFatigueBefore}/{target.maxFatigue}, FLOW {Mathf.Max(0, targetFlowBefore)}\n" +
                $"- 공격 행동: {GetActionDebugName(atkInstance)} / 값 {atkInstance.currentValue} / 기본 소모 {atkInstance.currentCost} / 실제 소모 {attackUseCost}\n" +
                $"- 방어 행동: {GetActionDebugName(defInstance)} / 값 {defValue} / 기본 소모 {(defInstance != null ? defInstance.currentCost : 0)} / 실제 소모 {(defInstance != null ? defenseUseCost : 0)}\n" +
                $"- FLOW 계산: 이전 {Mathf.Max(0, flowBeforeCalculation)} / 소모 {flowDamage} / 현재 {Mathf.Max(0, activeUnit.currentFlow)} / 계산식 {flowFormula}\n" +
                $"- 공격자 현재: {GetUnitDebugStats(activeUnit)}\n" +
                $"- 방어자 현재: {GetUnitDebugStats(target)}");

            Debug.Log($"[공방 후 상태] {activeUnit.unitName}: {activeUnit.Status} / {target.unitName}: {target.Status}");

            TriggerActionPairEffectTiming(ActionEffect.TriggerTiming.OnActionFinished, atkInstance, defInstance);
            RegisterTurnFinishedContext(activeUnit, target, atkInstance, defInstance);
            RegisterTurnFinishedContext(target, activeUnit, defInstance, atkInstance);

            // 흐름이 0 이하로 떨어지면 남은 피로도와 상관없이 턴 종료
            if (activeUnit.currentFlow <= 0)
            {
                Debug.Log($"흐름이 0 이하로 떨어져 공격 턴이 강제 종료됩니다! {activeUnit.Status}");
                var evtFlowDep = new VisualEvent(VisualEventType.FlowDepleted,
                    $"[{activeUnit.unitName}] Flow depleted! Turn Ends.")
                {
                    sourceUnit = activeUnit
                };
                SnapshotUnits(evtFlowDep);
                result.events.Add(evtFlowDep);
                break;
            }

            // 공방 사이클 종료 마커 (비주얼 딜레이용)
            var evtCycle = new VisualEvent(VisualEventType.ActionCycleEnd);
            SnapshotUnits(evtCycle);
            result.events.Add(evtCycle);

            actionIndex++;
        }

        foreach (ActionEffectContext context in turnFinishedEffectContexts)
        {
            context.selfAction.TriggerEffects(ActionEffect.TriggerTiming.OnTurnFinished, context);
        }

        return result;
    }

    #endregion



    // 타겟을 찾는 헬퍼 함수
    Unit GetTarget()
    {
        List<Unit> targetList = currentTurnState == TurnState.PlayerTurn ? field.enemies : field.allies;
        foreach (Unit u in targetList)
        {
            if (!u.isDead) return u;
        }
        return null;
    }

    private void AwardPendingEnemyGold()
    {
        foreach (Unit enemy in field.enemies)
        {
            if (enemy == null || !enemy.isDead)
                continue;

            int goldBefore = RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : 0;
            AwardGold(enemy);
            int goldAfter = RunEconomyManager.Instance != null ? RunEconomyManager.Instance.CurrentGold : goldBefore;

            if (goldAfter > goldBefore)
                Debug.Log($"[BattleManager] Victory fallback awarded pending gold for [{enemy.unitName}].");
        }
    }

    // 외부(UI 등)에서 플레이어 행동 장착이 끝났음을 알릴 때 호출하는 함수
    public bool ConfirmPlayerAction()
    {
        if (!ActionSelectionPolicy.CanConfirmPlayerAction(pendingPlayerActionUnit, pendingPlayerEnemyUnit, pendingPlayerActionIsAttackTurn))
        {
            Debug.Log("[BattleManager] 현재 행동 선택 규칙에 따라 플레이어 행동 실행이 보류되었습니다.");
            return false;
        }

        isPlayerActionConfirmed = true;
        return true;
    }

    // 플레이어의 행동 장착(입력 대기) 및 UI 처리를 담당하는 캡슐화된 코루틴
    IEnumerator WaitForPlayerAction(Unit activeUnit, Unit target)
    {
        // 아군(플레이어)이 관여하지 않는 턴이면 입력 대기 없이 바로 종료
        if (currentTurnState != TurnState.PlayerTurn && target.unitType != Unit.UnitType.Ally)
            yield break;

        Unit playerUnit = currentTurnState == TurnState.PlayerTurn ? activeUnit : target;
        Unit enemyUnit = currentTurnState == TurnState.PlayerTurn ? target : activeUnit;
        bool isAttackTurn = currentTurnState == TurnState.PlayerTurn;
        pendingPlayerActionUnit = playerUnit;
        pendingPlayerEnemyUnit = enemyUnit;
        pendingPlayerActionIsAttackTurn = isAttackTurn;
        
        string actionType = isAttackTurn ? "공격" : "수비";
        Debug.Log($"플레이어 {actionType} 행동 선택 대기 중... (실행 버튼 입력)");
        UpdateDebugText($"Select {actionType} actions, then press Execute");

        // UI 이벤트 구독자가 있다면 대기 (UI가 아예 없으면 자동 스킵)
        if (OnPlayerActionRequest != null)
        {
            isPlayerActionConfirmed = false;
            
            // UI 등에 입력 처리를 요청 (Broadcast)
            OnPlayerActionRequest.Invoke(playerUnit, enemyUnit, isAttackTurn);
            
            // ConfirmPlayerAction()이 호출될 때까지 대기
            yield return new WaitUntil(() => isPlayerActionConfirmed);
            
            // 처리 완료 방송
            OnPlayerActionCompleted?.Invoke();
        }
        else
        {
            Debug.LogWarning("UI 이벤트 구독자가 없어 플레이어 입력을 건너뜁니다.");
        }
    }
    #endregion
}
