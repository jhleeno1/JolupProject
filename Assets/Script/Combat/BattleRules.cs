using UnityEngine;

public class BattleRules : MonoBehaviour
{
    [Header("테스트용 2번 적 데이터")]
    public UnitData secondEnemyData;
    
    private bool isSecondEnemySpawned = false;

    void Start()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnUnitDied += HandleUnitDied;
            BattleManager.Instance.OnBattleEnded += HandleBattleEnded;
        }
    }

    void OnDestroy()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnUnitDied -= HandleUnitDied;
            BattleManager.Instance.OnBattleEnded -= HandleBattleEnded;
        }
    }

    private void HandleUnitDied(Unit deadUnit)
    {
        // 적이 죽었고, 아직 2번 적이 스폰되지 않았다면 스폰 규칙 발동
        if (deadUnit.unitType == Unit.UnitType.Enemy && !isSecondEnemySpawned)
        {
            Debug.Log($"[BattleRules] 적 유닛({deadUnit.unitName}) 사망 확인! 상황 발생을 감지하여 2번 적 스폰 규칙을 발동합니다.");
            isSecondEnemySpawned = true;
            
            if (secondEnemyData != null)
            {
                BattleManager.Instance.ChangeEnemy(secondEnemyData, true); // true: 기존 전투 코루틴 정지 후 재시작
            }
            else
            {
                Debug.LogWarning("[BattleRules] 2번 적 데이터(secondEnemyData)가 인스펙터에 할당되지 않았습니다!");
            }
        }
    }

    private void HandleBattleEnded(bool hasAlly, bool hasEnemy)
    {
        // 더 이상 리스폰 규칙 등이 남아있지 않아 최종적으로 전투가 종료되었을 때의 상황 보고
        Debug.Log($"[BattleRules] 전투 종료 상황 발생! 생존 아군 여부: {hasAlly} / 생존 적군 여부: {hasEnemy}");
    }
}
