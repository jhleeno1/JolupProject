using UnityEngine;

public class GameTester : MonoBehaviour
{
    [Header("연결할 매니저")]
    public StageManager stageManager;
    
    private int currentRound = 1;

    void Start()
    {
        Debug.Log("게임을 시작합니다! [Space]를 눌러 1라운드를 시작하세요.");
    }

    void Update()
    {
        // 스페이스바를 누르면 다음 라운드 시작 (적 스폰 및 테마 변경 확인)
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log($"=== {currentRound} 라운드 시작 ===");
            
            // StageManager에게 라운드 준비를 명령합니다.
            stageManager.PrepareNextRound(currentRound);
            
            currentRound++;
        }

        // 엔터키(Return)를 누르면 라운드 종료 (독늪 등 환경 효과 발동 확인)
        if (Input.GetKeyDown(KeyCode.Return)) 
        {
            Debug.Log($"=== 라운드 종료! 환경 효과 발동 ===");
            
            // StageManager에게 환경 효과 발동을 명령합니다.
            stageManager.ApplyStageHazards();
        }
    }
}