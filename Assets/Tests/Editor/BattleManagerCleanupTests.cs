using NUnit.Framework;
using UnityEngine;

public class BattleManagerCleanupTests
{
    private GameObject battleManagerObject;
    private BattleManager battleManager;

    [SetUp]
    public void SetUp()
    {
        battleManagerObject = new GameObject("BattleManagerCleanupTests-BattleManager");
        battleManager = battleManagerObject.AddComponent<BattleManager>();
        battleManager.field = new BattleField();
    }

    [TearDown]
    public void TearDown()
    {
        if (battleManagerObject != null)
            Object.DestroyImmediate(battleManagerObject);
    }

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
