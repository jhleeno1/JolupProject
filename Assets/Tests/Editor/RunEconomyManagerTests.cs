using NUnit.Framework;
using UnityEngine;

public class RunEconomyManagerTests
{
    private GameObject economyObject;
    private RunEconomyManager economyManager;

    [SetUp]
    public void SetUp()
    {
        economyObject = new GameObject("RunEconomyManagerTests");
        economyManager = economyObject.AddComponent<RunEconomyManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (economyObject != null)
            Object.DestroyImmediate(economyObject);
    }

    [Test]
    public void InitializeFromLoad_RestoresSavedGold()
    {
        economyManager.ResetRun();
        economyManager.InitializeFromLoad(17);

        Assert.That(economyManager.CurrentGold, Is.EqualTo(17));
    }
}
