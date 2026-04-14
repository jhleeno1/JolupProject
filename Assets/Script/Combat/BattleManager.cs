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
            StopAllCoroutines(); // 진행 중이던 기존 전투 코루틴 정지
            StartCoroutine(BattleLoop());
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

    public BattleField field = new BattleField();
    
    // 현재 누구의 턴인지 관리하는 전역 변수
    public TurnState currentTurnState = TurnState.None;
    private bool isPlayerActionConfirmed = false;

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
                yield return null;

                // 타겟 지정 이벤트 발생 -> 타겟 유닛이 방어 행동 리스트를 채움
                OnTargetSelected?.Invoke(target);

                // UI 생성, 버튼 이벤트 등록 및 사용자 입력을 대기하는 로직을 분리된 코루틴으로 위임
                yield return WaitForPlayerAction(activeUnit, target);

                // ----------------------------------------------------
                // [신규 로직] 단일 프레임 동기 연산 및 큐 기반 전투 판정
                // ----------------------------------------------------
                Queue<System.Action> visualQueue = new Queue<System.Action>();
                ExecuteTurnLogic(activeUnit, target, visualQueue);

                // 연산된 시각적 연출들을 순차적으로 재생 완료할 때까지 대기
                yield return PlayTurnVisuals(visualQueue);

                if (target != null) target.isDefending = false;
                Debug.Log($"--- [{activeUnit.unitName}] 턴 종료 --- {activeUnit.Status}\n");
                UpdateDebugText($"[{activeUnit.unitName}] Turn Ended");
                OnTurnEnded?.Invoke(activeUnit);
                yield return null;
            }
        }
    }

    /// <summary>
    /// yield가 전혀 사용되지 않는 void형 전투 내부 로직 계산 함수입니다.
    /// 스탯 변화를 임시 시뮬레이션하여 즉시 판정하되, 실제 적용과 연출은 큐(비동기)에 저장합니다.
    /// </summary>
    private void ExecuteTurnLogic(Unit activeUnit, Unit target, Queue<System.Action> visualQueue)
    {
        int actionIndex = 0;
        
        // 현재 스탯 시뮬레이션을 위한 지역 변수 (이후 공격을 계속할지 판정하기 위해 복사)
        int simTargetHp = target.currentHp;
        int simActiveFatigue = activeUnit.currentFatigue;
        int simActiveFlow = activeUnit.currentFlow;
        int simTargetFatigue = target.currentFatigue;

        while (actionIndex < activeUnit.plannedAttackActions.Count)
        {
            // 람다 변수 캡쳐(Capture)를 위한 루프 변수 지역화
            int currentIndex = actionIndex; 

            if (simTargetHp <= 0 || target.isDead)
            {
                visualQueue.Enqueue(() => {
                    Debug.Log($"타겟이 사망하여 턴을 종료합니다. {activeUnit.Status}");
                    UpdateDebugText($"[{target.unitName}] is Dead! Turn Ends.");
                });
                break;
            }

            ActionInstance atkInstance = activeUnit.plannedAttackActions[currentIndex];
            
            // 피로도 부족 시뮬레이션
            if (simActiveFatigue < atkInstance.currentCost)
            {
                visualQueue.Enqueue(() => {
                    Debug.Log($"피로도가 부족하여 더 이상 행동할 수 없습니다. {activeUnit.Status}");
                    UpdateDebugText($"[{activeUnit.unitName}] is exhausted! Turn Ends.");
                });
                break;
            }

            // 시뮬레이션 값 선차감
            simActiveFatigue -= atkInstance.currentCost;
            
            // 수비 인스턴스 색출 및 피로도 시뮬레이션 연산
            ActionInstance defInstance = null;
            if (currentIndex < target.plannedDefenseActions.Count)
            {
                ActionInstance plannedDef = target.plannedDefenseActions[currentIndex];
                if (simTargetFatigue >= plannedDef.currentCost)
                {
                    simTargetFatigue -= plannedDef.currentCost;
                    defInstance = plannedDef;
                }
                else
                {
                    visualQueue.Enqueue(() => {
                        Debug.Log($"{target.unitName}은(는) 피로도가 부족하여 수비 행동을 할 수 없습니다! {target.Status}");
                    });
                }
            }

            int defValue = defInstance != null && defInstance.baseAction.type == ActionType.Defend ? defInstance.currentValue : 0;
            
            // --------- 1. 공격 발동 로직 (큐 삽입) ---------
            visualQueue.Enqueue(() => {
                atkInstance.TriggerOnExecuted(activeUnit, currentIndex);
                atkInstance.isExecuted = true;
                activeUnit.currentFatigue -= atkInstance.currentCost; // 실제 스탯 감소
                
                Debug.Log($"{activeUnit.unitName}의 공격 시도! (공격 값: {atkInstance.currentValue}, 소모 피로도: {atkInstance.currentCost}) {activeUnit.Status}");
                UpdateDebugText($"[{activeUnit.unitName}] Attacks! (Value: {atkInstance.currentValue})");
                activeUnit.TriggerAttack();
            });
            visualQueue.Enqueue(null); // null은 0.5초 딜레이 마커

            // --------- 2. 방어 발동 로직 (큐 삽입) ---------
            if (defInstance != null && defValue > 0)
            {
                visualQueue.Enqueue(() => {
                    defInstance.TriggerOnExecuted(target, currentIndex);
                    defInstance.isExecuted = true;
                    target.currentFatigue -= defInstance.currentCost; // 실제 스탯 감소
                    
                    Debug.Log($"{target.unitName}의 수비! (수비 값: {defValue}, 소모 피로도: {defInstance.currentCost}) {target.Status}");
                    UpdateDebugText($"[{target.unitName}] Defends! (Value: {defValue})");
                    target.TriggerDefend();
                });
                visualQueue.Enqueue(null);
            }
            else if (currentIndex >= target.plannedDefenseActions.Count)
            {
                visualQueue.Enqueue(() => {
                    Debug.Log($"{target.unitName}은(는) 수비 행동이 없습니다!");
                    UpdateDebugText($"[{target.unitName}] has no defense left!");
                });
                visualQueue.Enqueue(null);
            }

            // --------- 3. 데미지 및 공방 결과 판정 (큐 삽입) ---------
            int finalDamage = 0;
            int flowDamage = 0;
            
            if (atkInstance.currentValue > defValue)
            {
                // 미리 시뮬레이션에 데미지 적용 (죽었는지 판별용)
                finalDamage = atkInstance.currentValue - defValue;
                simTargetHp -= finalDamage;
                
                visualQueue.Enqueue(() => {
                    Debug.Log($"공격이 수비를 뚫었습니다! ({atkInstance.currentValue} > {defValue}) 예상 피해: {finalDamage}");
                    UpdateDebugText($"Attack succeeds! [{target.unitName}] takes {finalDamage} damage.");
                });
                visualQueue.Enqueue(null);
                visualQueue.Enqueue(() => { target.TakeDamage(finalDamage); });
            }
            else if (defValue > atkInstance.currentValue)
            {
                int sum = defValue + atkInstance.currentValue;
                if (sum > 0)
                {
                    flowDamage = (defValue - atkInstance.currentValue) * 100 / sum;
                    simActiveFlow -= flowDamage;
                    
                    visualQueue.Enqueue(() => {
                        activeUnit.currentFlow -= flowDamage;
                        Debug.Log($"수비 성공! 수비 값이 높아 {activeUnit.unitName}의 흐름이 {flowDamage}만큼 차감! {activeUnit.Status}");
                        UpdateDebugText($"Defense succeeds! [{activeUnit.unitName}] loses {flowDamage} Flow.");
                    });
                    visualQueue.Enqueue(null);
                }
            }
            else
            {
                visualQueue.Enqueue(() => {
                    target.TriggerDefend();
                    Debug.Log($"공격과 수비가 팽팽하게 맞섰습니다! ({atkInstance.currentValue} == {defValue})");
                    UpdateDebugText($"Draw! No damage or Flow lost.");
                });
                visualQueue.Enqueue(null);
            }

            // 한 공방 사이클 종료
            visualQueue.Enqueue(() => {
                OnActionExecuted?.Invoke(activeUnit, target, atkInstance);
                Debug.Log($"[공방 후 상태] {activeUnit.unitName}: {activeUnit.Status} / {target.unitName}: {target.Status}");
            });

            // --------- 4. 공격자 흐름 고갈 판정 ---------
            if (simActiveFlow <= 0)
            {
                visualQueue.Enqueue(() => {
                    Debug.Log($"흐름이 0 이하로 떨어져 공격 턴이 강제 종료됩니다! {activeUnit.Status}");
                    UpdateDebugText($"[{activeUnit.unitName}] Flow depleted! Turn Ends.");
                });
                visualQueue.Enqueue(null);
                break;
            }

            visualQueue.Enqueue(null); // 다음 공격 전 딜레이
            actionIndex++;
        }
    }

    /// <summary>
    /// 계산이 완료되어 저장된 전투 연출(Action)들을 순차적으로 보여주기 위한 코루틴 함수입니다.
    /// </summary>
    IEnumerator PlayTurnVisuals(Queue<System.Action> visualQueue)
    {
        while (visualQueue.Count > 0)
        {
            var command = visualQueue.Dequeue();
            if (command == null)
            {
                // 마커(null)를 만났을 때 0.5초 연출 대기
                yield return new WaitForSeconds(0.5f);
            }
            else
            {
                // 실제 액션 (데미지 적용, UI 갱신, 로그 표출 등) 실행
                command.Invoke();
                // UI 반영을 등 안전성을 위해 1프레임 즉시 양보
                yield return null;
            }
        }
    }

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

    // 외부(UI 등)에서 플레이어 행동 장착이 끝났음을 알릴 때 호출하는 함수
    public void ConfirmPlayerAction()
    {
        isPlayerActionConfirmed = true;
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
