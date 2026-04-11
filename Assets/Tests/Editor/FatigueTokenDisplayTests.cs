using NUnit.Framework;
using UnityEngine;

public class FatigueTokenDisplayTests
{
    [Test]
    public void FormatTokenValue_ConvertsInternalTokensToDisplayText()
    {
        Assert.That(FatigueDisplayFormatter.FormatTokenValue(10), Is.EqualTo("5"));
        Assert.That(FatigueDisplayFormatter.FormatTokenValue(3), Is.EqualTo("1.5"));
        Assert.That(FatigueDisplayFormatter.FormatTokenValue(2), Is.EqualTo("1"));
        Assert.That(FatigueDisplayFormatter.FormatTokenValue(1), Is.EqualTo("0.5"));
        Assert.That(FatigueDisplayFormatter.FormatTokenValue(-1), Is.EqualTo("-0.5"));
    }

    [Test]
    public void EquipAction_DefenseCostThree_AllowsExactlyThreePlansFromTenTokens()
    {
        var unitObject = new GameObject("Unit");
        var action = ScriptableObject.CreateInstance<Action>();

        try
        {
            var unit = unitObject.AddComponent<Unit>();
            unit.maxFatigue = 10;
            unit.currentFatigue = 10;

            action.type = ActionType.Defend;
            action.cost = 3;
            action.value = 0;

            var deckAction = new DeckAction(action);

            var first = unit.EquipAction(deckAction);
            var second = unit.EquipAction(deckAction);
            var third = unit.EquipAction(deckAction);
            var fourth = unit.EquipAction(deckAction);

            Assert.That(first, Is.True);
            Assert.That(second, Is.True);
            Assert.That(third, Is.True);
            Assert.That(fourth, Is.False);
            Assert.That(unit.plannedDefenseActions.Count, Is.EqualTo(3));
        }
        finally
        {
            Object.DestroyImmediate(unitObject);
            Object.DestroyImmediate(action);
        }
    }
}
