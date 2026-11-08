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
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "NormalEnemy_Hit.png");
        foreach (string name in new[] { "attackMotion", "defendMotion", "hitMotion" })
        {
            var motion = Get(data, name);
            Assert.That(Get(motion, "enabled"), Is.True, name);
            Assert.That(((IList)Get(motion, "sprites"))[0], Is.EqualTo(sprite), name);
        }
        Assert.That(Get(Get(data, "idleMotion"), "visualPrefab"), Is.Not.Null);
        Assert.That(Get(data, "hitDisplayDuration"), Is.EqualTo(1f));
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
        yield return Wait(0.3f);
        Assert.That(Get(visual, "currentState").ToString(), Is.EqualTo("Idle"));
        Assert.That(root.transform.localPosition, Is.EqualTo(Vector3.zero));
        UnityEngine.Object.Destroy(root);
        UnityEngine.Object.Destroy(data);
        yield return new ExitPlayMode();
    }
}
