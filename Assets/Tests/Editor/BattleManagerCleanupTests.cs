using NUnit.Framework;
using UnityEngine;

/// <summary>
/// BattleManager의 전투 종료 후 정리(Cleanup) 기능을 검증하는 에디터 테스트입니다.
///
/// 테스트 대상:
///   1. StopBattleLoop()  — 전투 루프 중단 시 턴 상태 초기화 및 대기 중인 플레이어 액션 콜백 처리
///   2. ClearBattleField() — 전투 필드의 유닛(적/아군) 오브젝트 제거
///
/// 게임 오버, 허브 복귀, 재시작 등의 흐름에서 BattleManager가 남은 전투 상태를
/// 올바르게 정리하는지 확인하여 중복 유닛이나 좀비 코루틴이 남지 않도록 보장합니다.
/// </summary>
public class BattleManagerCleanupTests
{
    private GameObject battleManagerObject;
    private BattleManager battleManager;

    /// <summary>
    /// 각 테스트 실행 전, 격리된 테스트 환경을 위해
    /// 임시 BattleManager 게임오브젝트와 빈 BattleField를 생성합니다.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        battleManagerObject = new GameObject("BattleManagerCleanupTests-BattleManager");
        battleManager = battleManagerObject.AddComponent<BattleManager>();
        battleManager.field = new BattleField();
    }

    /// <summary>
    /// 각 테스트 종료 후, 생성했던 게임오브젝트를 즉시 파괴하여
    /// 다른 테스트에 영향을 주지 않도록 정리합니다.
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        if (battleManagerObject != null)
            Object.DestroyImmediate(battleManagerObject);
    }

    /// <summary>
    /// StopBattleLoop() 호출 시:
    ///   - currentTurnState가 TurnState.None으로 초기화되는지 확인
    ///   - 플레이어 턴 진행 중이었다면 OnPlayerActionCompleted 콜백이 1회 발생하는지 확인
    ///
    /// 전투 루프가 중단될 때 UI나 코루틴이 플레이어 입력을 영원히 기다리는
    /// 교착 상태에 빠지지 않도록, 대기 중인 액션 완료 이벤트를 강제로 발행합니다.
    /// </summary>
    [Test]
    public void StopBattleLoop_ResetsTurnStateAndCompletesPendingPlayerAction()
    {
        int completedCount = 0;
        battleManager.currentTurnState = BattleManager.TurnState.PlayerTurn;
        battleManager.OnPlayerActionCompleted += () => completedCount++;

        battleManager.StopBattleLoop();

        Assert.That(battleManager.currentTurnState, Is.EqualTo(BattleManager.TurnState.None));
        Assert.That(completedCount, Is.EqualTo(1));
    }

    /// <summary>
    /// ClearBattleField(clearAllies: true) 호출 시:
    ///   - 적군 리스트가 비어있는지 확인
    ///   - 아군 리스트도 비어있는지 확인
    ///
    /// 게임 오버 → 허브 복귀 시 모든 유닛을 완전히 제거해야
    /// 다음 런에서 중복 유닛이 생성되지 않습니다.
    /// </summary>
    [Test]
    public void ClearBattleField_WhenClearAlliesTrue_RemovesEnemiesAndAllies()
    {
        Unit enemy = new GameObject("enemy").AddComponent<Unit_Enemy>();
        Unit ally = new GameObject("ally").AddComponent<Unit_Player>();
        battleManager.field.enemies.Add(enemy);
        battleManager.field.allies.Add(ally);

        battleManager.ClearBattleField(clearAllies: true);

        Assert.That(battleManager.field.enemies, Is.Empty);
        Assert.That(battleManager.field.allies, Is.Empty);

        Object.DestroyImmediate(enemy.gameObject);
        Object.DestroyImmediate(ally.gameObject);
    }

    /// <summary>
    /// ClearBattleField(clearAllies: false) 호출 시:
    ///   - 적군 리스트만 비워지는지 확인
    ///   - 아군 리스트는 그대로 유지되는지 확인 (원본 참조 동일성 검증)
    ///
    /// 스테이지 간 전환(적만 교체)처럼 아군을 유지한 채
    /// 적군만 제거해야 하는 상황에서 사용됩니다.
    /// </summary>
    [Test]
    public void ClearBattleField_WhenClearAlliesFalse_KeepsAllies()
    {
        Unit enemy = new GameObject("enemy").AddComponent<Unit_Enemy>();
        Unit ally = new GameObject("ally").AddComponent<Unit_Player>();
        battleManager.field.enemies.Add(enemy);
        battleManager.field.allies.Add(ally);

        battleManager.ClearBattleField(clearAllies: false);

        Assert.That(battleManager.field.enemies, Is.Empty);
        Assert.That(battleManager.field.allies, Has.Count.EqualTo(1));
        Assert.That(battleManager.field.allies[0], Is.SameAs(ally));

        Object.DestroyImmediate(enemy.gameObject);
        Object.DestroyImmediate(ally.gameObject);
    }
}
