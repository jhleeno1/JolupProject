using System.Collections;
using UnityEngine;

/// <summary>
/// 게임의 전체적인 흐름(스테이지 진행, 유닛 생성 등)을 통제하는 총괄 매니저입니다.
/// 로그라이크 특성에 맞춰 플레이어는 한 번만 생성하여 상태를 유지하고, 적은 매 층마다 새로 생성합니다.
/// </summary>
public class StageManager : MonoBehaviour
{
    // 다른 스크립트에서 쉽게 접근할 수 있도록 싱글톤 패턴 적용
    public static StageManager Instance { get; private set; }

    [Header("진행 정보")]
    public int currentStage = 1; // 현재 플레이어가 위치한 층수

    [Header("유닛 데이터")]
    [Tooltip("로그라이크의 기반이 될 아군 및 적군의 기본 데이터(ScriptableObject)")]
    public UnitData allyUnit;
    public UnitData enemyUnit; 

    [Header("프리팹 및 위치")]
    [Tooltip("화면에 유닛을 생성할 때 사용할 기본 프리팹과 소환 위치")]
    public GameObject unitPrefab;
    public Transform allyPosition;
    public Transform enemyPosition;

    void Awake()
    {
        // 씬 내에 StageManager가 하나만 존재하도록 처리
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // 1. 게임 시작 시, 1층에 맞는 맵을 세팅하라고 MapManager에게 지시합니다.
        if (MapManager.Instance != null) 
            MapManager.Instance.UpdateMap(currentStage);

        // 2. 플레이어와 첫 번째 적을 씬에 생성합니다.
        SetupPlayer(); 
        SpawnEnemy();  
        
        // 3. 모든 세팅이 끝났으므로 전투 매니저(TestLogic)에게 전투 루프를 시작하라고 지시합니다.
        TestLogic.Instance.StartBattle();
    }

    /// <summary>
    /// 플레이어 유닛을 생성하고 초기화합니다.
    /// (주의: 이 함수는 게임을 통틀어 단 한 번만 호출되므로 HP와 같은 로그라이크 진행 데이터가 초기화되지 않고 유지됩니다.)
    /// </summary>
    void SetupPlayer()
    {
        if (allyUnit == null) return;
        
        // 지정된 위치에 플레이어 프리팹을 생성
        Vector3 pos = allyPosition != null ? allyPosition.position : Vector3.zero;
        GameObject allyObj = Instantiate(unitPrefab, pos, Quaternion.identity);
        allyObj.name = "Ally_" + allyUnit.unitName;
        
        // 프리팹에 기본 Unit 스크립트가 있다면 지우고, 플레이어 전용 스크립트(Unit_Player)를 붙여줍니다.
        Unit_Player ally = allyObj.GetComponent<Unit_Player>();
        if (ally == null)
        {
            Destroy(allyObj.GetComponent<Unit>());
            ally = allyObj.AddComponent<Unit_Player>();
        }
        
        // 데이터 주입 및 전투 매니저의 아군 리스트에 등록
        ally.Init(allyUnit);
        TestLogic.Instance.field.allies.Add(ally); 
    }

    /// <summary>
    /// 현재 스테이지에 등장할 적군을 생성합니다.
    /// 이전 스테이지의 죽은 적은 메모리에서 깔끔하게 삭제합니다.
    /// </summary>
    void SpawnEnemy()
    {
        if (enemyUnit == null) return;

        // 이전 전투에서 필드에 남아있는 적 오브젝트들을 완전히 파괴하여 잔여물을 치웁니다.
        foreach (var oldEnemy in TestLogic.Instance.field.enemies)
        {
            if (oldEnemy != null) Destroy(oldEnemy.gameObject);
        }
        TestLogic.Instance.field.enemies.Clear(); // 리스트도 비워줍니다.

        // 지정된 위치에 적 프리팹을 생성
        Vector3 pos = enemyPosition != null ? enemyPosition.position : Vector3.zero;
        GameObject enemyObj = Instantiate(unitPrefab, pos, Quaternion.identity);
        enemyObj.name = $"Enemy_{enemyUnit.unitName}_Stage_{currentStage}"; // 구분을 위해 층수 명시
        
        // 적 전용 스크립트(Unit_Enemy) 부착
        Unit_Enemy enemy = enemyObj.GetComponent<Unit_Enemy>();
        if (enemy == null)
        {
            Destroy(enemyObj.GetComponent<Unit>());
            enemy = enemyObj.AddComponent<Unit_Enemy>();
        }
        
        // 데이터 주입 및 전투 매니저의 적군 리스트에 등록
        enemy.Init(enemyUnit);
        TestLogic.Instance.field.enemies.Add(enemy); 
        
        // 텍스트 UI 갱신 요청
        TestLogic.Instance.UpdateDebugText($"Stage {currentStage}: {enemy.unitName} appears!");
    }

    /// <summary>
    /// TestLogic(전투 매니저)에서 적이 전멸했을 때 호출하는 함수입니다.
    /// 다음 스테이지로 넘어가는 코루틴을 실행합니다.
    /// </summary>
    public void StageClear()
    {
        TestLogic.Instance.UpdateDebugText($"Stage {currentStage} Cleared!");
        StartCoroutine(NextStageRoutine());
    }

    /// <summary>
    /// TestLogic(전투 매니저)에서 아군이 전멸했을 때 호출하는 함수입니다.
    /// </summary>
    public void GameOver()
    {
        TestLogic.Instance.UpdateDebugText("Player Dead. Game Over!");
        // 차후 여기에 패배 UI 팝업, 메인 화면으로 돌아가기 등의 로직을 추가하면 됩니다.
    }

    /// <summary>
    /// 스테이지 클리어 후 잠시 대기했다가 다음 층을 준비하고 전투를 재개하는 코루틴입니다.
    /// </summary>
    IEnumerator NextStageRoutine()
    {
        // 플레이어가 승리의 여운을 느끼고 텍스트를 읽을 수 있도록 1.5초 대기
        yield return new WaitForSeconds(1.5f); 

        // 층수 증가
        currentStage++; 
        
        // 층수가 올랐으니 MapManager에게 맵을 바꿔야 하는지 확인하라고 알림
        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(currentStage);

        // 플레이어의 '일회성' 전투 상태(장착된 행동 등)를 깔끔하게 초기화
        // (단, currentHp나 currentFatigue 등 누적되는 데이터는 건드리지 않음)
        foreach(var ally in TestLogic.Instance.field.allies)
        {
            ally.plannedAttackActions.Clear();
            ally.plannedDefenseActions.Clear();
            ally.isDefending = false;
        }

        // 새로운 적을 뽑고
        SpawnEnemy(); 
        
        // 멈춰있던 전투 매니저에게 새 전투를 시작하라고 지시
        TestLogic.Instance.StartBattle(); 
    }
}