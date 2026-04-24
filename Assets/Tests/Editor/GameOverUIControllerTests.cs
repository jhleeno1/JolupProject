using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class GameOverUIControllerTests
{
    private GameOverUIController controller;

    [SetUp]
    public void SetUp()
    {
        controller = GameOverUIController.CreateRuntimeInstance();
    }

    [TearDown]
    public void TearDown()
    {
        if (controller != null)
            Object.DestroyImmediate(controller.gameObject);

    }

    [Test]
    public void RuntimeReturnToHubButton_HidesPanelWhenClicked()
    {
        controller.Show(null);
        GameObject panelRoot = GetPrivateField<GameObject>(controller, "panelRoot");
        Button returnButton = GetPrivateField<Button>(controller, "button_ReturnToHub");

        returnButton.onClick.Invoke();

        Assert.That(panelRoot.activeSelf, Is.False);
    }

    [Test]
    public void RuntimeRestartButton_HidesPanelWhenClicked()
    {
        controller.Show(null);
        GameObject panelRoot = GetPrivateField<GameObject>(controller, "panelRoot");
        Button restartButton = GetPrivateField<Button>(controller, "button_RestartStage");

        restartButton.onClick.Invoke();

        Assert.That(panelRoot.activeSelf, Is.False);
    }

    private static T GetPrivateField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
        return (T)field.GetValue(target);
    }
}
