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
    [Header("테스트용 유닛: 이것은 테스트용으로, 그냥 할당해서 쓰는 거")]
    public UnitData allyUnit;
    public UnitData enemyUnit;

    [Header("테스트용 프리팹 및 위치 설정")]
    public GameObject unitPrefab;
    public Transform allyPosition;
    public Transform enemyPosition;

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
        foreach (Unit enemy in field.enemies)
        {
            if (enemy != null && enemy.gameObject != null)
            {
                enemy.OnDied -= HandleUnitDied;
                Destroy(enemy.gameObject);
            }
        }
        field.enemies.Clear();

        // 새로운 적 데이터 설정
        enemyUnit = newEnemyData;

        // 새로운 적 스폰
        SpawnEnemy(enemyUnit);

        Debug.Log($"적 유닛이 [{enemyUnit.unitName}](으)로 변경되었습니다.");
        UpdateDebugText($"Enemy changed to [{enemyUnit.unitName}]");

        // 전투 재시작 옵션이 활성화된 경우
        if (restartBattle)
        {
            StartBattle();
        }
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
        UpdateDebugText($"상황 발생: [{deadUnit.unitName}] 사망!");
        OnUnitDied?.Invoke(deadUnit);
    }
    #endregion

    #region Battle Logic
    public enum TurnState
    {
        None,
        PlayerTurn,
        EnemyTurn
    }

    public enum StepType
    {
        NormalClash,
        Exhausted,
        DefenderDead,
        FlowDepleted,
        Wait
    }

    public class CombatStep
    {
        public StepType type;
        public ActionInstance atkInstance;
        public ActionInstance defInstance;
        
        public int finalDamage;
        public int flowDamage;
        public int atkFatigueConsumed;
        public int defFatigueConsumed;
        
        public bool attackSucceeds;
        public bool defenseSucceeds;
        public bool isDraw;

        public float delayAfter = 0.5f;
        public string mainLogText;
        public List<string> debugLogs = new List<string>();
    }

    public BattleField field = new BattleField();
    public TurnState currentTurnState = TurnState.None;

    private Unit activeUnit;
    private Unit targetUnit;
    private bool isPlayerActionConfirmed = false;

    private Queue<CombatStep> playbackQueue = new Queue<CombatStep>();

    public void StartBattle()
    {
        Debug.Log("===== 전투 시작 =====");
        OnBattleStarted?.Invoke();
        StopAllCoroutines();
        StartCoroutine(BattleLoop());
    }

    private IEnumerator BattleLoop()
    {
        while (true)
        {
            if (!CanProceedBattle())
            {
                List<Unit> currentAlive = field.GetAllAliveUnits();
                bool allyAlive = currentAlive.Exists(u => field.allies.Contains(u));
                bool enemyAlive = currentAlive.Exists(u => field.enemies.Contains(u));

                if (allyAlive && !enemyAlive)
                {
                    Debug.Log("적 전멸! 전투 승리!");
                    OnBattleEnded?.Invoke(true, false);
                    if (StageManager.Instance != null) StageManager.Instance.StageClear();
                    yield break;
                }
                else if (!allyAlive && enemyAlive)
                {
                    Debug.Log("아군 전멸! 전투 패배!");
                    OnBattleEnded?.Invoke(false, true);
                    if (StageManager.Instance != null) StageManager.Instance.GameOver();
                    yield break;
                }
                
                yield break;
            }

            List<Unit> aliveUnits = field.GetAllAliveUnits();
            aliveUnits.Sort((a, b) => b.speed.CompareTo(a.speed));

            foreach (Unit activeUnit in aliveUnits)
            {
                if (activeUnit.isDead) continue;
                this.activeUnit = activeUnit;

                currentTurnState = activeUnit.unitType == Unit.UnitType.Ally ? TurnState.PlayerTurn : TurnState.EnemyTurn;

                Debug.Log($"\n--- [{activeUnit.unitName}]의 턴 ---");
                activeUnit.StartTurn();
                Debug.Log($"턴 시작 상태: {activeUnit.Status}");
                UpdateDebugText($"[{activeUnit.unitName}] Turn Started");

                OnTurnStarted?.Invoke(activeUnit);

                targetUnit = GetTarget();
                if (targetUnit == null)
                {
                    OnTurnEnded?.Invoke(activeUnit);
                    continue;
                }

                Debug.Log($"타겟 설정: {targetUnit.unitName} {targetUnit.Status}");
                UpdateDebugText($"[{activeUnit.unitName}] targets [{targetUnit.unitName}]");
                targetUnit.isDefending = true; 
                OnTargetSelected?.Invoke(targetUnit);

                yield return WaitForPlayerAction();

                ProcessTurnLogic();
                
                yield return PlayVisualsCoroutine();

                if (targetUnit != null) targetUnit.isDefending = false;
                Debug.Log($"--- [{activeUnit.unitName}] 턴 종료 --- {activeUnit.Status}\n");
                UpdateDebugText($"[{activeUnit.unitName}] Turn Ended");
                OnTurnEnded?.Invoke(activeUnit);
            }
        }
    }

    private IEnumerator PlayVisualsCoroutine()
    {
        while (playbackQueue.Count > 0)
        {
            CombatStep step = playbackQueue.Dequeue();
            
            // 로그 출력
            foreach (string log in step.debugLogs) Debug.Log(log);
            if (!string.IsNullOrEmpty(step.mainLogText)) UpdateDebugText(step.mainLogText);

            // 단계 분기 처리
            if (step.type == StepType.DefenderDead || step.type == StepType.Exhausted || step.type == StepType.FlowDepleted)
            {
                yield return new WaitForSeconds(step.delayAfter);
                continue;
            }

            // 정상 교전(NormalClash)의 경우 데이터 적용 및 시각화 즉시 실행
            if (step.atkInstance != null)
            {
                step.atkInstance.isExecuted = true;
                activeUnit.currentFatigue -= step.atkFatigueConsumed;
                activeUnit.TriggerAttack();
            }

            if (step.defInstance != null)
            {
                step.defInstance.isExecuted = true;
                targetUnit.currentFatigue -= step.defFatigueConsumed;
            }

            if (step.attackSucceeds)
            {
                targetUnit.TriggerDefend(); // 우선 방어 모션 취한 뒤 피격될 수도 있음(또는 즉시 피격)
                targetUnit.TakeDamage(step.finalDamage);
            }
            else if (step.defenseSucceeds)
            {
                targetUnit.TriggerDefend();
                activeUnit.currentFlow -= step.flowDamage;
            }
            else
            {
                targetUnit.TriggerDefend();
            }

            // 액션 처리가 끝난 직후 이벤트 전파
            if (step.atkInstance != null)
            {
                OnActionExecuted?.Invoke(activeUnit, targetUnit, step.atkInstance);
            }

            yield return new WaitForSeconds(step.delayAfter); // 다음 스텝까지의 딜레이
        }
    }

    private void ProcessTurnLogic()
    {
        playbackQueue.Clear();

        // 현재 상태 복사 (연산용)
        int simAttackerFatigue = activeUnit.currentFatigue;
        int simAttackerFlow = activeUnit.currentFlow;
        int simDefenderFatigue = targetUnit.currentFatigue;
        int simTargetHp = targetUnit.currentHp;
        int simTargetShield = targetUnit.currentShield;

        int actionIndex = 0;

        while (actionIndex < activeUnit.plannedAttackActions.Count)
        {
            CombatStep step = new CombatStep { type = StepType.NormalClash };

            if (simTargetHp <= 0)
            {
                step.type = StepType.DefenderDead;
                step.debugLogs.Add($"타겟이 사망하여 턴을 종료합니다.");
                step.mainLogText = $"[{targetUnit.unitName}] is Dead! Turn Ends.";
                playbackQueue.Enqueue(step);
                break;
            }

            ActionInstance atkInstance = activeUnit.plannedAttackActions[actionIndex];
            
            // 주의: TriggerOnExecuted는 현재 연산 페이즈에서 직접 호출해버리면 버프/상태 업데이트가 즉시 반영됨.
            atkInstance.TriggerOnExecuted(activeUnit, actionIndex);

            if (simAttackerFatigue < atkInstance.currentCost)
            {
                step.type = StepType.Exhausted;
                step.debugLogs.Add($"피로도가 부족하여 더 이상 행동할 수 없습니다.");
                step.mainLogText = $"[{activeUnit.unitName}] is exhausted! Turn Ends.";
                playbackQueue.Enqueue(step);
                break;
            }

            simAttackerFatigue -= atkInstance.currentCost;
            step.atkInstance = atkInstance;
            step.atkFatigueConsumed = atkInstance.currentCost;
            
            step.debugLogs.Add($"{activeUnit.unitName}의 공격 시도! (공격 값: {atkInstance.currentValue}, 소모 피로도: {atkInstance.currentCost})");
            step.mainLogText = $"[{activeUnit.unitName}] Attacks! (Value: {atkInstance.currentValue})";

            ActionInstance defInstance = null;
            if (actionIndex < targetUnit.plannedDefenseActions.Count)
            {
                ActionInstance plannedDef = targetUnit.plannedDefenseActions[actionIndex];
                plannedDef.TriggerOnExecuted(targetUnit, actionIndex);

                if (simDefenderFatigue >= plannedDef.currentCost)
                {
                    simDefenderFatigue -= plannedDef.currentCost;
                    defInstance = plannedDef;
                    step.defInstance = defInstance;
                    step.defFatigueConsumed = plannedDef.currentCost;
                }
                else
                {
                    step.debugLogs.Add($"{targetUnit.unitName}은(는) 피로도가 부족하여 수비 행동을 할 수 없습니다!");
                }
            }

            int defValue = 0;
            if (defInstance != null && defInstance.baseAction.type == ActionType.Defend)
            {
                defValue = defInstance.currentValue;
                step.debugLogs.Add($"{targetUnit.unitName}의 수비! (수비 값: {defValue}, 소모 피로도: {defInstance.currentCost})");
            }
            else if (defInstance == null && actionIndex >= targetUnit.plannedDefenseActions.Count)
            {
                step.debugLogs.Add($"{targetUnit.unitName}은(는) 수비 행동이 없습니다!");
            }

            // 데미지 판정
            if (atkInstance.currentValue > defValue)
            {
                step.attackSucceeds = true;
                int finalDamage = atkInstance.currentValue - defValue;
                step.finalDamage = finalDamage;
                step.debugLogs.Add($"공격이 수비를 뚫었습니다! ({atkInstance.currentValue} > {defValue}) 예상 피해: {finalDamage}");
                
                // 임시 체력 깎기
                int damageAfterShield = Mathf.Max(0, finalDamage - simTargetShield);
                simTargetShield = Mathf.Max(0, simTargetShield - finalDamage);
                simTargetHp -= damageAfterShield;
            }
            else if (defValue > atkInstance.currentValue)
            {
                step.defenseSucceeds = true;
                int sum = defValue + atkInstance.currentValue;
                if (sum > 0)
                {
                    int flowDamage = (defValue - atkInstance.currentValue) * 100 / sum;
                    simAttackerFlow -= flowDamage;
                    step.flowDamage = flowDamage;
                    step.debugLogs.Add($"수비 성공! 수비 값이 공격 값보다 높아 {activeUnit.unitName}의 흐름이 {flowDamage}만큼 차감되었습니다!");
                }
            }
            else
            {
                step.isDraw = true;
                step.debugLogs.Add($"공격과 수비가 팽팽하게 맞섰습니다! ({atkInstance.currentValue} == {defValue}) 데미지 및 흐름 차감 없음.");
            }

            playbackQueue.Enqueue(step);

            if (simAttackerFlow <= 0)
            {
                CombatStep exhaustStep = new CombatStep { type = StepType.FlowDepleted };
                exhaustStep.debugLogs.Add($"흐름이 0 이하로 떨어져 공격 턴이 강제 종료됩니다!");
                exhaustStep.mainLogText = $"[{activeUnit.unitName}] Flow depleted! Turn Ends.";
                playbackQueue.Enqueue(exhaustStep);
                break;
            }

            actionIndex++;
        }
    }

    private bool CanProceedBattle()
    {
        List<Unit> aliveUnits = field.GetAllAliveUnits();
        bool hasAlly = aliveUnits.Exists(u => field.allies.Contains(u));
        bool hasEnemy = aliveUnits.Exists(u => field.enemies.Contains(u));
        return hasAlly && hasEnemy;
    }

    private Unit GetTarget()
    {
        List<Unit> targetList = currentTurnState == TurnState.PlayerTurn ? field.enemies : field.allies;
        foreach (Unit u in targetList)
        {
            if (!u.isDead) return u;
        }
        return null;
    }

    public void ConfirmPlayerAction()
    {
        isPlayerActionConfirmed = true;
    }

    private IEnumerator WaitForPlayerAction()
    {
        if (currentTurnState != TurnState.PlayerTurn && targetUnit.unitType != Unit.UnitType.Ally)
            yield break;

        Unit playerUnit = currentTurnState == TurnState.PlayerTurn ? activeUnit : targetUnit;
        Unit enemyUnit = currentTurnState == TurnState.PlayerTurn ? targetUnit : activeUnit;
        bool isAttackTurn = currentTurnState == TurnState.PlayerTurn;

        string actionType = isAttackTurn ? "공격" : "수비";
        Debug.Log($"플레이어 {actionType} 행동 선택 대기 중... (실행 버튼 입력)");
        UpdateDebugText($"Select {actionType} actions, then press Execute");

        if (OnPlayerActionRequest != null)
        {
            isPlayerActionConfirmed = false;
            OnPlayerActionRequest.Invoke(playerUnit, enemyUnit, isAttackTurn);
            yield return new WaitUntil(() => isPlayerActionConfirmed);
            OnPlayerActionCompleted?.Invoke();
        }
        else
        {
            Debug.LogWarning("UI 이벤트 구독자가 없어 플레이어 입력을 건너뜁니다.");
        }
    }
    #endregion
}
