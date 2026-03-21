using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TestLogic : MonoBehaviour
{
    public enum TurnState
    {
        None,
        PlayerTurn,
        EnemyTurn
    }

    public static TestLogic Instance { get; private set; }

    public BattleField field = new BattleField();

    public event System.Action<Unit> OnTurnStarted;
    public event System.Action<Unit> OnTurnEnded;
    public event System.Action<Unit> OnTargetSelected;

    // 외부(UI 등)와의 연동을 위한 이벤트
    public event System.Action<string> OnCombatLogUpdated;
    public event System.Action<Unit, Unit, bool> OnPlayerActionRequest;
    public event System.Action OnPlayerActionCompleted;

    // 전투가 끝났을 때 외부(StageManager 등)에 알리기 위한 이벤트
    public event System.Action OnBattleWon;
    public event System.Action OnBattleLost;

    // 현재 누구의 턴인지 관리하는 전역 변수
    public TurnState currentTurnState = TurnState.None;
    private bool isPlayerActionConfirmed = false;

    [Header("테스트용 유닛")]
    public UnitData allyUnit;
    public UnitData enemyUnit;

    [Header("테스트용 프리팹 및 위치 설정")]
    public GameObject unitPrefab;
    public Transform allyPosition;
    public Transform enemyPosition;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        SetupDummyData();
        // StageManager가 적을 스폰한 뒤 호출하도록 여기서는 주석 처리합니다.
        // StartCoroutine(BattleLoop());
    }
    
    public void StartBattle()
    {
        StartCoroutine(BattleLoop());
    }

    // 테스트를 위한 더미 유닛과 행동 세팅
    void SetupDummyData()
    {
        if (allyUnit != null)
        {
            Vector3 pos = allyPosition != null ? allyPosition.position : Vector3.zero;
            GameObject allyObj = unitPrefab != null ? Instantiate(unitPrefab, pos, Quaternion.identity) : new GameObject("Ally_" + allyUnit.unitName);
            allyObj.name = "Ally_" + allyUnit.unitName;
            
            Unit_Player ally = allyObj.GetComponent<Unit_Player>();
            if (ally == null)
            {
                Unit existing = allyObj.GetComponent<Unit>();
                if (existing != null) Destroy(existing);
                ally = allyObj.AddComponent<Unit_Player>();
            }
            
            ally.Init(allyUnit);
            field.allies.Add(ally);
        }
        else
        {
            Debug.LogWarning("아군 유닛 데이터(allyUnit)가 인스펙터에 할당되지 않았습니다!");
        }

        if (enemyUnit != null)
        {
            Vector3 pos = enemyPosition != null ? enemyPosition.position : Vector3.zero;
            GameObject enemyObj = unitPrefab != null ? Instantiate(unitPrefab, pos, Quaternion.identity) : new GameObject("Enemy_" + enemyUnit.unitName);
            enemyObj.name = "Enemy_" + enemyUnit.unitName;
            
            Unit_Enemy enemy = enemyObj.GetComponent<Unit_Enemy>();
            if (enemy == null)
            {
                Unit existing = enemyObj.GetComponent<Unit>();
                if (existing != null) Destroy(existing);
                enemy = enemyObj.AddComponent<Unit_Enemy>();
            }
            
            enemy.Init(enemyUnit);
            field.enemies.Add(enemy);
        }
        else
        {
            Debug.LogWarning("적군 유닛 데이터(enemyUnit)가 인스펙터에 할당되지 않았습니다!");
        }
    }

    void UpdateDebugText(string message)
    {
        OnCombatLogUpdated?.Invoke(message);
    }

    IEnumerator BattleLoop()
    {
        Debug.Log("===== 전투 시작 =====");

        while (true)
        {
            List<Unit> aliveUnits = field.GetAllAliveUnits();

            // 진영별 생존자 확인 (승패 판정)
            bool hasAlly = aliveUnits.Exists(u => field.allies.Contains(u));
            bool hasEnemy = aliveUnits.Exists(u => field.enemies.Contains(u));

            if (!hasAlly || !hasEnemy)
            {
                Debug.Log("===== 전투 종료 =====");
                if (hasAlly) 
                { 
                    Debug.Log("아군 승리!"); UpdateDebugText("Ally Wins!"); 
                    OnBattleWon?.Invoke(); // 승리 이벤트 발생
                }
                else if (hasEnemy) 
                { 
                    Debug.Log("적군 승리!"); UpdateDebugText("Enemy Wins!"); 
                    OnBattleLost?.Invoke(); // 패배 이벤트 발생
                }
                else { 
                    Debug.Log("무승부!"); UpdateDebugText("Draw!"); 
                }
                yield break;
            }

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

                int actionIndex = 0;

                // 3. 예정된 공격 행동 목록 순차적 실행
                while (actionIndex < activeUnit.plannedAttackActions.Count)
                {
                    if (target.isDead)
                    {
                        Debug.Log($"타겟이 사망하여 턴을 종료합니다. {activeUnit.Status}");
                        UpdateDebugText($"[{target.unitName}] is Dead! Turn Ends.");
                        yield return null;
                        break;
                    }

                    Action atkAction = activeUnit.plannedAttackActions[actionIndex];
                    
                    // 피로도 체크
                    if (activeUnit.currentFatigue < atkAction.cost)
                    {
                        Debug.Log($"피로도가 부족하여 더 이상 행동할 수 없습니다. {activeUnit.Status}");
                        UpdateDebugText($"[{activeUnit.unitName}] is exhausted! Turn Ends.");
                        yield return null;
                        break;
                    }

                    activeUnit.currentFatigue -= atkAction.cost;
                    Debug.Log($"{activeUnit.unitName}의 공격 시도! (공격 값: {atkAction.value}, 소모 피로도: {atkAction.cost}) {activeUnit.Status}");
                    UpdateDebugText($"[{activeUnit.unitName}] Attacks! (Value: {atkAction.value})");
                    yield return null; // 공격 후 잠시 대기

                    // 타겟의 수비 행동 가져오기
                    Action defAction = null;
                    if (actionIndex < target.plannedDefenseActions.Count)
                    {
                        Action plannedDef = target.plannedDefenseActions[actionIndex];
                        if (target.currentFatigue >= plannedDef.cost)
                        {
                            target.currentFatigue -= plannedDef.cost;
                            defAction = plannedDef;
                        }
                        else
                        {
                            Debug.Log($"{target.unitName}은(는) 피로도가 부족하여 수비 행동을 할 수 없습니다! {target.Status}");
                        }
                    }

                    // 5. 공방 처리
                    int defValue = 0;
                    if (defAction != null && defAction.type == ActionType.Defend)
                    {
                        defValue = defAction.value;
                        Debug.Log($"{target.unitName}의 수비! (수비 값: {defValue}, 소모 피로도: {defAction.cost}) {target.Status}");
                        UpdateDebugText($"[{target.unitName}] Defends! (Value: {defValue})");
                        yield return null; // 방어 후 잠시 대기
                    }
                    else if (defAction == null && actionIndex >= target.plannedDefenseActions.Count)
                    {
                        Debug.Log($"{target.unitName}은(는) 수비 행동이 없습니다!");
                        UpdateDebugText($"[{target.unitName}] has no defense left!");
                        yield return null;
                    }

                    if (atkAction.value > defValue)
                    {
                        // 공격 성공: 수비 값을 뺀 만큼 데미지 적용
                        int finalDamage = atkAction.value - defValue;
                        Debug.Log($"공격이 수비를 뚫었습니다! ({atkAction.value} > {defValue}) 예상 피해: {finalDamage}");
                        UpdateDebugText($"Attack succeeds! [{target.unitName}] takes {finalDamage} damage.");
                        yield return null;
                        target.TakeDamage(finalDamage);
                    }
                    else if (defValue > atkAction.value)
                    {
                        // 수비 성공: 공식에 따라 공격자의 흐름 차감
                        int sum = defValue + atkAction.value;
                        if (sum > 0)
                        {
                            int flowDamage = (defValue - atkAction.value) * 100 / sum;
                            activeUnit.currentFlow -= flowDamage;
                            Debug.Log($"수비 성공! 수비 값이 공격 값보다 높아 {activeUnit.unitName}의 흐름이 {flowDamage}만큼 차감되었습니다! {activeUnit.Status}");
                            UpdateDebugText($"Defense succeeds! [{activeUnit.unitName}] loses {flowDamage} Flow.");
                            yield return null;
                        }
                    }
                    else
                    {
                        // 무승부
                        Debug.Log($"공격과 수비가 팽팽하게 맞섰습니다! ({atkAction.value} == {defValue}) 데미지 및 흐름 차감 없음.");
                        UpdateDebugText($"Draw! No damage or Flow lost.");
                        yield return null;
                    }

                    Debug.Log($"[공방 후 상태] {activeUnit.unitName}: {activeUnit.Status} / {target.unitName}: {target.Status}");

                    // 6. 흐름이 0 이하로 떨어지면 남은 피로도와 상관없이 턴 종료
                    if (activeUnit.currentFlow <= 0)
                    {
                        Debug.Log($"흐름이 0 이하로 떨어져 공격 턴이 강제 종료됩니다! {activeUnit.Status}");
                        UpdateDebugText($"[{activeUnit.unitName}] Flow depleted! Turn Ends.");
                        yield return null;
                        break;
                    }

                    yield return new WaitForSeconds(0.5f); // 다음 공방 전 대기
                    actionIndex++;
                }

                if (target != null) target.isDefending = false;
                Debug.Log($"--- [{activeUnit.unitName}] 턴 종료 --- {activeUnit.Status}\n");
                UpdateDebugText($"[{activeUnit.unitName}] Turn Ended");
                OnTurnEnded?.Invoke(activeUnit);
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
}