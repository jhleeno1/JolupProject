using System.Collections;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// StageRouteManager의 런 흐름(Run Flow) 관련 기능을 검증하는 에디터 테스트입니다.
///
/// 테스트 대상:
///   1. SetRunConfiguration() / CurrentRunConfiguration — 런 설정 주입 및 조회
///   2. NextStageRoutine() — 최종 스테이지 도달 시 OnRunCleared 이벤트 발행
///
/// 이 테스트들은 로비에서 선택한 스테이지 설정이 StageRouteManager에 올바르게
/// 저장되고, 모든 스테이지를 클리어했을 때 런 종료 이벤트가 정상 발행되어
/// 허브 복귀 흐름으로 이어지는지를 보장합니다.
/// </summary>
public class StageRouteManagerRunFlowTests
{
    private GameObject routeManagerObject;
    private StageRouteManager routeManager;

    /// <summary>
    /// 각 테스트 실행 전, 격리된 StageRouteManager 인스턴스를 생성합니다.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        routeManagerObject = new GameObject("StageRouteManagerRunFlowTests-RouteManager");
        routeManager = routeManagerObject.AddComponent<StageRouteManager>();
    }

    /// <summary>
    /// 각 테스트 종료 후, 생성했던 게임오브젝트를 파괴합니다.
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        if (routeManagerObject != null)
            Object.DestroyImmediate(routeManagerObject);
    }

    /// <summary>
    /// SetRunConfiguration()으로 주입한 StageRunConfiguration이
    /// CurrentRunConfiguration 프로퍼티를 통해 동일한 참조로 반환되는지 확인합니다.
    ///
    /// 목적: 로비에서 선택한 런 설정이 게임 오버 후 재시작 시에도
    /// 동일한 설정을 재사용할 수 있도록 올바르게 저장되는지 검증합니다.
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
    /// 현재 스테이지가 최종 보스 스테이지(FinalBossStageNumber)에 도달한 상태에서
    /// NextStageRoutine()을 실행하면 OnRunCleared 이벤트가 발행되는지 확인합니다.
    ///
    /// 목적: 모든 스테이지를 클리어한 뒤 RouteManager가 "런 완료" 이벤트를 발행하여
    /// StageManager → ReturnToHubAfterRunEnd() 흐름이 정상적으로 트리거되는지 검증합니다.
    ///
    /// 구현 참고:
    ///   - NextStageRoutine()은 private 메서드이므로 리플렉션으로 호출합니다.
    ///   - DrainCoroutine()으로 코루틴을 동기적으로 소진하여 에디터 테스트에서 실행합니다.
    /// </summary>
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

    /// <summary>
    /// 리플렉션을 이용해 private 메서드 NextStageRoutine()을 호출합니다.
    /// Unity 코루틴(IEnumerator)을 반환하므로, DrainCoroutine()으로 동기 실행해야 합니다.
    /// </summary>
    private static IEnumerator InvokeNextStageRoutine(StageRouteManager manager)
    {
        System.Reflection.MethodInfo method = typeof(StageRouteManager).GetMethod(
            "NextStageRoutine",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        return (IEnumerator)method.Invoke(manager, null);
    }

    /// <summary>
    /// 코루틴(IEnumerator)을 MoveNext()로 동기적으로 소진합니다.
    /// 무한 루프 방지를 위해 최대 반복 횟수를 8회로 제한합니다.
    /// Unity 에디터 테스트에서는 StartCoroutine()을 사용할 수 없으므로
    /// 이 방식으로 코루틴 로직을 동기적으로 실행/검증합니다.
    /// </summary>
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
