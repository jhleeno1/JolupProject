using System.Collections;
using NUnit.Framework;
using UnityEngine;

public class StageRouteManagerRunFlowTests
{
    private GameObject routeManagerObject;
    private StageRouteManager routeManager;

    [SetUp]
    public void SetUp()
    {
        routeManagerObject = new GameObject("StageRouteManagerRunFlowTests-RouteManager");
        routeManager = routeManagerObject.AddComponent<StageRouteManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (routeManagerObject != null)
            Object.DestroyImmediate(routeManagerObject);
    }

    [Test]
    public void CurrentRunConfiguration_ReturnsSelectedConfiguration()
    {
        StageRunConfiguration config = ScriptableObject.CreateInstance<StageRunConfiguration>();

        routeManager.SetRunConfiguration(config);

        Assert.That(routeManager.CurrentRunConfiguration, Is.SameAs(config));
        Object.DestroyImmediate(config);
    }

    [Test]
    public void NextStageRoutine_FiresRunClearedWhenRouteIsComplete()
    {
        bool runCleared = false;
        routeManager.OnRunCleared += () => runCleared = true;
        routeManager.currentStage = StageRouteManager.FinalBossStageNumber;

        IEnumerator routine = InvokeNextStageRoutine(routeManager);
        DrainCoroutine(routine);

        Assert.That(runCleared, Is.True);
    }

    private static IEnumerator InvokeNextStageRoutine(StageRouteManager manager)
    {
        System.Reflection.MethodInfo method = typeof(StageRouteManager).GetMethod(
            "NextStageRoutine",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        return (IEnumerator)method.Invoke(manager, null);
    }

    private static void DrainCoroutine(IEnumerator routine)
    {
        int guard = 0;
        while (routine.MoveNext())
        {
            guard++;
            Assert.That(guard, Is.LessThan(8));
        }
    }
}
