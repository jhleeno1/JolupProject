using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
using System.Reflection;

public class FatigueTokenDisplayTests
{
    private const string RuntimeAssemblyName = "Assembly-CSharp";

    [Test]
    public void FormatTokenValue_ConvertsInternalTokensToDisplayText()
    {
        Type formatterType = GetRuntimeType("FatigueDisplayFormatter");
        MethodInfo formatTokenValue = formatterType.GetMethod("FormatTokenValue", BindingFlags.Public | BindingFlags.Static);

        Assert.That(formatTokenValue.Invoke(null, new object[] { 10 }), Is.EqualTo("5"));
        Assert.That(formatTokenValue.Invoke(null, new object[] { 3 }), Is.EqualTo("1.5"));
        Assert.That(formatTokenValue.Invoke(null, new object[] { 2 }), Is.EqualTo("1"));
        Assert.That(formatTokenValue.Invoke(null, new object[] { 1 }), Is.EqualTo("0.5"));
        Assert.That(formatTokenValue.Invoke(null, new object[] { -1 }), Is.EqualTo("-0.5"));
    }

    [Test]
    public void EquipAction_DefenseCostThree_AllowsExactlyThreePlansFromTenTokens()
    {
        var unitObject = new GameObject("Unit");
        Type unitType = GetRuntimeType("Unit");
        Type actionType = GetRuntimeType("Action");
        Type actionEnumType = GetRuntimeType("ActionType");
        Type deckActionType = GetRuntimeType("DeckAction");
        var action = ScriptableObject.CreateInstance(actionType);

        try
        {
            var unit = unitObject.AddComponent(unitType);
            SetField(unit, "maxFatigue", 10);
            SetProperty(unit, "currentFatigue", 10);

            SetField(action, "type", Enum.Parse(actionEnumType, "Defend"));
            SetField(action, "cost", 3);
            SetField(action, "value", 0);

            object deckAction = Activator.CreateInstance(deckActionType, action);

            var first = (bool)InvokeMethod(unit, "EquipAction", deckAction);
            var second = (bool)InvokeMethod(unit, "EquipAction", deckAction);
            var third = (bool)InvokeMethod(unit, "EquipAction", deckAction);
            var fourth = (bool)InvokeMethod(unit, "EquipAction", deckAction);

            Assert.That(first, Is.True);
            Assert.That(second, Is.True);
            Assert.That(third, Is.True);
            Assert.That(fourth, Is.False);
            Assert.That(GetCollectionCount(GetFieldValue(unit, "plannedDefenseActions")), Is.EqualTo(3));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(unitObject);
            UnityEngine.Object.DestroyImmediate(action);
        }
    }

    private static Type GetRuntimeType(string typeName)
    {
        Type runtimeType = Type.GetType($"{typeName}, {RuntimeAssemblyName}");
        Assert.That(runtimeType, Is.Not.Null, $"Could not resolve runtime type '{typeName}' from {RuntimeAssemblyName}.");
        return runtimeType;
    }

    private static void SetField(object instance, string fieldName, object value)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {instance.GetType().Name}.");
        field.SetValue(instance, value);
    }

    private static object GetFieldValue(object instance, string fieldName)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {instance.GetType().Name}.");
        return field.GetValue(instance);
    }

    private static void SetProperty(object instance, string propertyName, object value)
    {
        PropertyInfo property = instance.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.That(property, Is.Not.Null, $"Missing property '{propertyName}' on {instance.GetType().Name}.");
        property.SetValue(instance, value);
    }

    private static object InvokeMethod(object instance, string methodName, params object[] args)
    {
        MethodInfo method = instance.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
        Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {instance.GetType().Name}.");
        return method.Invoke(instance, args);
    }

    private static int GetCollectionCount(object collection)
    {
        Assert.That(collection, Is.Not.Null);
        return ((ICollection)collection).Count;
    }
}
