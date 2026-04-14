using NUnit.Framework;
using TMPro;
using UnityEngine;

public class GoldTextUITests
{
    private GameObject economyObject;
    private RunEconomyManager economyManager;
    private GameObject textObject;
    private TextMeshProUGUI goldText;

    [SetUp]
    public void SetUp()
    {
        economyObject = new GameObject("RunEconomyManagerTests");
        economyManager = economyObject.AddComponent<RunEconomyManager>();

        textObject = new GameObject("GoldTextUI", typeof(RectTransform), typeof(CanvasRenderer));
        goldText = textObject.AddComponent<TextMeshProUGUI>();
    }

    [TearDown]
    public void TearDown()
    {
        if (textObject != null)
            Object.DestroyImmediate(textObject);

        if (economyObject != null)
            Object.DestroyImmediate(economyObject);
    }

    [Test]
    public void OnEnable_ShowsCurrentGold()
    {
        economyManager.InitializeFromLoad(12);

        textObject.AddComponent<GoldTextUI>();

        Assert.That(goldText.text, Is.EqualTo("Gold: 12"));
    }

    [Test]
    public void OnGoldChanged_RefreshesDisplayedGold()
    {
        economyManager.InitializeFromLoad(4);
        textObject.AddComponent<GoldTextUI>();

        economyManager.AddGold(3);

        Assert.That(goldText.text, Is.EqualTo("Gold: 7"));
    }
}
