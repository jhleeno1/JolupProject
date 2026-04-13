using NUnit.Framework;
using UnityEngine;

public class ShopStateRepositoryTests
{
    private GameObject repositoryObject;
    private RunShopStateRepository repository;

    [SetUp]
    public void SetUp()
    {
        repositoryObject = new GameObject("RunShopStateRepositoryTests");
        repository = repositoryObject.AddComponent<RunShopStateRepository>();
        repository.ResetRun();
    }

    [TearDown]
    public void TearDown()
    {
        if (repositoryObject != null)
            Object.DestroyImmediate(repositoryObject);
    }

    [Test]
    public void ExportStates_ReturnsDeepCopy()
    {
        ShopNodeState state = repository.GetOrCreateState(3, "shop", null);
        state.isVisited = true;
        state.rolledOfferIds.Add("offer-a");
        state.SetRemainingStock("offer-a", 2);

        var exportedStates = repository.ExportStates();

        state.rolledOfferIds[0] = "offer-b";
        state.SetRemainingStock("offer-a", 0);

        Assert.That(exportedStates, Has.Count.EqualTo(1));
        Assert.That(exportedStates[0].rolledOfferIds[0], Is.EqualTo("offer-a"));
        Assert.That(exportedStates[0].GetRemainingStock("offer-a"), Is.EqualTo(2));
    }

    [Test]
    public void ImportStates_ReplacesCurrentRunState()
    {
        ShopNodeState importedState = new ShopNodeState
        {
            stageNumber = 5,
            nodeId = "shop"
        };
        importedState.rolledOfferIds.Add("offer-x");
        importedState.SetRemainingStock("offer-x", 1);

        repository.ImportStates(new System.Collections.Generic.List<ShopNodeState> { importedState });

        Assert.That(repository.TryGetState(5, "shop", out ShopNodeState restoredState), Is.True);
        Assert.That(restoredState.rolledOfferIds, Has.Count.EqualTo(1));
        Assert.That(restoredState.rolledOfferIds[0], Is.EqualTo("offer-x"));
    }
}
