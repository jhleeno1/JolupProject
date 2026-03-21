using UnityEngine;
using System.Collections;
using System.Collections.Generic; // 리스트 사용을 위해 추가
using System.Linq;               // 정렬(OrderByDescending)을 위해 추가

public enum BattleState { Start, PlayerTurn, EnemyTurn, Won, Lost }

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    [Header("Battle Setup")]
    public Player_You playerUnit;
    public Enemy_You enemyUnit;
    public BattleState state;

    // --- 추가된 변수들 ---
    private List<Unit_You> turnOrder = new List<Unit_You>();
    private int currentTurnIndex = 0;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        state = BattleState.Start;
        StartCoroutine(SetupBattle());
    }

    IEnumerator SetupBattle()
    {
        Debug.Log("전투 준비: 속도를 비교합니다...");
        
        // 참여 유닛들을 리스트에 넣고 속도순(내림차순)으로 정렬
        turnOrder = new List<Unit_You> { playerUnit, enemyUnit };
        turnOrder = turnOrder.OrderByDescending(u => u.speed).ToList();

        Debug.Log($"선공: {turnOrder[0].unitName}, 후공: {turnOrder[1].unitName}");
        
        yield return new WaitForSeconds(1f);

        currentTurnIndex = 0;
        StartNextTurn();
    }

    void StartNextTurn()
    {
        // 모든 유닛이 행동했다면 다시 처음부터
        if (currentTurnIndex >= turnOrder.Count)
        {
            currentTurnIndex = 0;
        }

        Unit_You activeUnit = turnOrder[currentTurnIndex];

        if (activeUnit is Player_You)
        {
            state = BattleState.PlayerTurn;
            PlayerTurn();
        }
        else
        {
            state = BattleState.EnemyTurn;
            StartCoroutine(EnemyTurn());
        }
    }

    void PlayerTurn()
    {
        playerUnit.ExecuteTurn();
    }

    // 공격 버튼 클릭 시 호출
    public void OnAttackButton()
    {
        if (state != BattleState.PlayerTurn) return;
        StartCoroutine(PerformPlayerAttack());
    }

    IEnumerator PerformPlayerAttack()
    {
        enemyUnit.TakeDamage(playerUnit.damage);
        
        if (enemyUnit.IsDead)
        {
            state = BattleState.Won;
            EndBattle();
        }
        else
        {
            yield return new WaitForSeconds(1f);
            OnActionComplete(); // 턴 종료 알림
        }
    }
    // 방어 버튼 클릭 시 호출 (유니티 버튼에서 이 함수를 연결하세요)
    public void OnDefenseButton()
    {
        // 플레이어 턴이 아닐 때는 클릭 방지
        if (state != BattleState.PlayerTurn) return;
        
        StartCoroutine(PerformPlayerDefend());
    }

    IEnumerator PerformPlayerDefend()
    {
        // 플레이어의 방어 상태를 true로 변경
        playerUnit.isDefending = true; 
        Debug.Log($"{playerUnit.unitName}이(가) 방어 자세를 취합니다!");

        yield return new WaitForSeconds(1f);

        // 행동이 끝났음을 알리고 다음 순서로 넘김
        OnActionComplete(); 
    }
    IEnumerator EnemyTurn()
    {
        enemyUnit.ExecuteTurn();
        yield return new WaitForSeconds(1f);

        playerUnit.TakeDamage(enemyUnit.damage);

        if (playerUnit.IsDead)
        {
            state = BattleState.Lost;
            EndBattle();
        }
        else
        {
            yield return new WaitForSeconds(1f);
            OnActionComplete(); // 턴 종료 알림
        }
    }

    public void OnActionComplete()
    {
        currentTurnIndex++;
        StartNextTurn();
    }

    void EndBattle()
    {
        if (state == BattleState.Won) Debug.Log("승리!");
        else if (state == BattleState.Lost) Debug.Log("패배...");
    }
}