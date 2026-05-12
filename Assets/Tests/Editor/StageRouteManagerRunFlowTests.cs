using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// StageRouteManager의 런 설정 보관과 라우트 완료 이벤트 발행을 검증하는 에디터 테스트입니다.
/// </summary>
public class StageRouteManagerRunFlowTests
{
    private GameObject routeManagerObject;
    private StageRouteManager routeManager;

    /// <summary>
    /// 각 테스트 실행 전에 격리된 StageRouteManager 인스턴스를 생성합니다.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        routeManagerObject = new GameObject("StageRouteManagerRunFlowTests-RouteManager");
        routeManager = routeManagerObject.AddComponent<StageRouteManager>();
    }

    /// <summary>
    /// 각 테스트 종료 뒤 생성된 게임 오브젝트를 파괴합니다.
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        if (routeManagerObject != null)
            Object.DestroyImmediate(routeManagerObject);
    }

    /// <summary>
    /// SetRunConfiguration으로 주입된 설정이 CurrentRunConfiguration으로 반환되는지 확인합니다.
    /// </summary>
    [Test]
    public void CurrentRunConfiguration_ReturnsSelectedConfiguration()
    {
        StageRunConfiguration config = ScriptableObject.CreateInstance<StageRunConfiguration>();

        routeManager.SetRunConfiguration(config);

        Assert.That(routeManager.CurrentRunConfiguration, Is.SameAs(config));
        Object.DestroyImmediate(config);
    }

    /// <summary>
    /// 단일 노드 라우트의 현재 노드를 완료하면 OnRunCleared 이벤트가 발행되는지 확인합니다.
    /// </summary>
    [Test]
    public void NotifyNodeCompleted_FiresRunClearedWhenRouteIsComplete()
    {
        StageRunConfiguration config = CreateSingleNodeRunConfiguration();
        routeManager.SetRunConfiguration(config);
        routeManager.InitializeNewRun();

        bool runCleared = false;
        routeManager.OnRunCleared += () => runCleared = true;

        routeManager.NotifyNodeCompleted(routeManager.CurrentNode.NodeUid);

        Assert.That(runCleared, Is.True);
        Object.DestroyImmediate(config.RouteConfiguration);
        Object.DestroyImmediate(config);
    }

    /// <summary>
    /// 테스트용 단일 노드 런 설정을 생성합니다.
    /// </summary>
    private static StageRunConfiguration CreateSingleNodeRunConfiguration()
    {
        StageRunConfiguration config = ScriptableObject.CreateInstance<StageRunConfiguration>();
        TutorialStageRouteConfiguration routeConfig = ScriptableObject.CreateInstance<TutorialStageRouteConfiguration>();
        TestStageNodeDefinition node = ScriptableObject.CreateInstance<TestStageNodeDefinition>();
        node.name = "test_node";

        SetPrivateField(node, "nodeId", "test_node");
        SetPrivateField(node, "displayName", "test_node");
        SetPrivateField(node, "nodeType", StageNodeType.Battle);
        SetPrivateField(routeConfig, "node", node);
        SetPrivateField(config, "routeConfiguration", routeConfig);

        return config;
    }

    /// <summary>
    /// 테스트용 ScriptableObject의 직렬화 필드 값을 설정합니다.
    /// </summary>
    private static void SetPrivateField(object target, string fieldName, object value)
    {
        System.Type currentType = target.GetType();
        while (currentType != null)
        {
            FieldInfo field = currentType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }

            currentType = currentType.BaseType;
        }

        Assert.Fail($"Missing field: {fieldName}");
    }

    private class TestStageNodeDefinition : StageNodeDefinition
    {
    }
}
