using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class NormalEnemyVisualTests
{
    private const string Folder = "Assets/ScriptableData/Unit/Visual/Visual_NormalEnemy/";
    private static Type VisualType => Type.GetType("UnitVisual, Assembly-CSharp", true);
    private static object Get(object obj, string field) => obj.GetType().GetField(field,
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    private static void Set(object obj, string field, object value) => obj.GetType().GetField(field).SetValue(obj, value);
    private static void State(Component visual, string state) => VisualType.GetMethod("SetState").Invoke(visual,
        new[] { Enum.Parse(Type.GetType("UnitVisualState, Assembly-CSharp", true), state) });

    // EditMode's test enumerator does not schedule WaitForSeconds like a MonoBehaviour coroutine.
    private static IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
    }

    [Test]
    public void ActionSettingsUsePurpleSpriteAndKeepIdlePrefab()
    {
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Folder + "UnitVisual_NormalEnemy.asset");
        foreach (string name in new[] { "attackMotion", "hitMotion" })
        {
            var motion = Get(data, name);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder +
                (name == "attackMotion" ? "NormalEnemy_Attack.png" : "NormalEnemy_Hit.png"));
            Assert.That(Get(motion, "enabled"), Is.True, name);
            Assert.That(((IList)Get(motion, "sprites"))[0], Is.EqualTo(sprite), name);
        }
        Assert.That(Get(Get(data, "idleMotion"), "visualPrefab"), Is.Not.Null);
        Assert.That(Get(data, "hitDisplayDuration"), Is.EqualTo(1f));
        var defend = Get(data, "defendMotion");
        Assert.That(Get(defend, "enabled"), Is.True);
        Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "NormalEnemy_Defend.png"), Is.Not.Null);
        Assert.That(((IList)Get(defend, "sprites"))[0], Is.EqualTo(
            AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "NormalEnemy_Defend.png")));
        Assert.That(Get(defend, "displayDuration"), Is.EqualTo(0.3f));
        Assert.That(Get(defend, "returnToIdle"), Is.True);
        Assert.That(Get(defend, "fitSpriteToIdlePrefab"), Is.True);
        Assert.That(Get(data, "defendOnResultOnly"), Is.True);
    }

    [UnityTest]
    public IEnumerator DefenseResultsPlayOnlyAfterResolution()
    {
        yield return new EnterPlayMode();
        var root = new GameObject("Defense result regression test");
        var managerType = Type.GetType("BattleManager, Assembly-CSharp", true);
        var manager = root.AddComponent(managerType);
        var playback = root.AddComponent(Type.GetType("BattleVisualManager, Assembly-CSharp", true));
        var unitType = Type.GetType("Unit, Assembly-CSharp", true);
        var attacker = new GameObject("Attacker").AddComponent(unitType);
        var defender = new GameObject("Defender").AddComponent(unitType);
        attacker.transform.SetParent(root.transform);
        defender.transform.SetParent(root.transform);
        var visual = defender.gameObject.AddComponent(VisualType);
        Set(defender, "unitVisual", visual);
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Folder + "UnitVisual_NormalEnemy.asset");
        VisualType.GetMethod("Initialize").Invoke(visual, new object[] { defender, data });
        var ruleSet = ScriptableObject.CreateInstance(Type.GetType("CombatRuleSet, Assembly-CSharp", true));
        var flow = ScriptableObject.CreateInstance(Type.GetType("LogFlowRule, Assembly-CSharp", true));
        ruleSet.GetType().GetField("flowRule", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ruleSet, flow);
        managerType.GetField("combatRuleSet", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, ruleSet);
        var attack = ScriptableObject.CreateInstance(Type.GetType("Action, Assembly-CSharp", true));
        var defense = ScriptableObject.CreateInstance(attack.GetType());
        Set(defense, "type", Enum.Parse(Type.GetType("ActionType, Assembly-CSharp", true), "Defend"));
        Set(attack, "value", 5);
        foreach (int defenseValue in new[] { 8, 5, 2, 6 })
        {
            bool zeroFlow = defenseValue == 6;
            foreach (string field in new[] { "minimumLoss", "maximumLoss" })
                flow.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(flow, zeroFlow ? 0 : 20);
            Set(defense, "value", defenseValue);
            foreach (var unit in new[] { attacker, defender })
            {
                unitType.GetProperty("currentHp").SetValue(unit, 100);
                unitType.GetProperty("currentFatigue").SetValue(unit, 100);
                unitType.GetProperty("currentFlow").SetValue(unit, 100);
            }
            var attacks = (IList)Get(attacker, "plannedAttackActions");
            var defenses = (IList)Get(defender, "plannedDefenseActions");
            attacks.Clear();
            defenses.Clear();
            object Instance(ScriptableObject action) => Activator.CreateInstance(
                Type.GetType("ActionInstance, Assembly-CSharp", true), Activator.CreateInstance(
                    Type.GetType("DeckAction, Assembly-CSharp", true), action));
            attacks.Add(Instance(attack));
            defenses.Add(Instance(defense));
            State(visual, "Idle");
            var result = managerType.GetMethod("ExecuteTurnLogic", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(manager, new object[] { attacker, defender });
            var events = (IList)Get(result, "events");
            bool sawPreparation = false, sawResult = false, sawFlow = false;
            var routine = (IEnumerator)playback.GetType().GetMethod("PlayTurnVisuals").Invoke(playback, new[] { result });
            foreach (var evt in events)
            {
                Assert.That(routine.MoveNext(), Is.True);
                string kind = Get(evt, "type").ToString();
                if (kind == "Defend")
                {
                    sawPreparation = true;
                    Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Idle"), "No premature defense image");
                }
                if (kind == "DefenseSucceeded" || kind == "Draw" || kind == "DamageDealt")
                {
                    sawResult = true;
                    Assert.That(kind, Is.EqualTo(defenseValue > 5 ? "DefenseSucceeded" : defenseValue == 5 ? "Draw" : "DamageDealt"));
                    Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo(defenseValue < 5 ? "Hit" : "Defend"));
                    Assert.That(((SpriteRenderer)Get(visual, "spriteRenderer")).sprite, Is.EqualTo(
                        AssetDatabase.LoadAssetAtPath<Sprite>(Folder + (defenseValue < 5 ? "NormalEnemy_Hit.png" : "NormalEnemy_Defend.png"))));
                }
                sawFlow |= kind == "FlowLost";
            }
            Assert.That(sawPreparation && sawResult, Is.True);
            Assert.That(sawFlow, Is.EqualTo(defenseValue > 5 && !zeroFlow));
            Assert.That(unitType.GetProperty("currentHp").GetValue(defender), Is.EqualTo(defenseValue < 5 ? 97 : 100));
            Assert.That(unitType.GetProperty("currentFlow").GetValue(attacker), Is.EqualTo(defenseValue > 5 && !zeroFlow ? 80 : 100));
            yield return Wait(defenseValue < 5 ? 1.1f : 0.4f);
            Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Idle"));
        }
        UnityEngine.Object.Destroy(root);
        foreach (var asset in new[] { attack, defense, flow, ruleSet }) UnityEngine.Object.Destroy(asset);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ActionsReturnAndNewActionsCancelOldReturn()
    {
        yield return new EnterPlayMode();
        var data = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ScriptableObject>(Folder + "UnitVisual_NormalEnemy.asset"));
        var root = new GameObject("Visual regression test");
        var renderer = new GameObject("Renderer").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(root.transform);
        var visual = root.AddComponent(VisualType);
        VisualType.GetMethod("Initialize").Invoke(visual, new object[] { null, data });
        yield return null;
        State(visual, "Attack");
        Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(2), "Only fallback and reaction renderers should remain active");
        Assert.That(renderer.enabled, Is.False, "Fallback must be hidden");
        yield return Wait(0.1f);
        State(visual, "Hit");
        yield return Wait(0.12f);
        Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Hit"));
        yield return Wait(1f);
        Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Idle"));
        Set(Get(data, "attackMotion"), "displayDuration", 0.4f);
        State(visual, "Attack");
        yield return Wait(0.25f);
        State(visual, "Attack");
        yield return Wait(0.2f);
        Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Attack"));
        yield return Wait(0.3f);
        Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Idle"));
        State(visual, "Defend");
        yield return Wait(0.4f);
        Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Idle"));
        Assert.That(root.transform.localPosition, Is.EqualTo(Vector3.zero));
        UnityEngine.Object.Destroy(root);
        UnityEngine.Object.Destroy(data);
        yield return new ExitPlayMode();
    }
}
