using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GameOverUIController의 런타임 생성 및 버튼 동작을 검증하는 에디터 테스트입니다.
///
/// 테스트 대상:
///   1. "허브로 복귀" 버튼 클릭 시 패널이 숨겨지는지
///   2. "같은 스테이지 재시작" 버튼 클릭 시 패널이 숨겨지는지
///
/// GameOverUIController.CreateRuntimeInstance()를 사용하여
/// 씬에 프리팹 없이도 코드만으로 게임 오버 UI 전체를 동적 생성하고,
/// 각 버튼의 onClick 이벤트가 정상적으로 패널을 비활성화하는지 확인합니다.
///
/// 참고: StageManager 참조를 null로 전달하므로 실제 상태 전환은 발생하지 않으며,
/// 순수하게 UI 패널의 Show/Hide 동작만 검증합니다.
/// </summary>
public class GameOverUIControllerTests
{
    private GameOverUIController controller;

    /// <summary>
    /// 각 테스트 시작 시 CreateRuntimeInstance()로 게임 오버 UI를 동적 생성합니다.
    /// Canvas, Panel, 버튼 2개(ReturnToHub, RestartStage)가 코드로 자동 구성됩니다.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        controller = GameOverUIController.CreateRuntimeInstance();
    }

    /// <summary>
    /// 테스트 종료 후, 동적 생성된 게임 오버 UI 오브젝트를 즉시 파괴합니다.
    /// </summary>
    [TearDown]
    public void TearDown()
    {
        if (controller != null)
            Object.DestroyImmediate(controller.gameObject);

    }

    /// <summary>
    /// "허브로 복귀(Return to Hub)" 버튼을 클릭하면:
    ///   - 게임 오버 패널(panelRoot)이 비활성화(activeSelf == false)되는지 확인
    ///
    /// 내부적으로 ReturnToHub() → Hide() 호출 흐름을 검증합니다.
    /// GameStateManager 싱글톤이 없으므로 상태 전환 로직은 실행되지 않고 UI 동작만 테스트됩니다.
    /// </summary>
    [Test]
    public void RuntimeReturnToHubButton_HidesPanelWhenClicked()
    {
        controller.Show();
        GameObject panelRoot = GetPrivateField<GameObject>(controller, "panelRoot");
        Button returnButton = GetPrivateField<Button>(controller, "button_ReturnToHub");

        returnButton.onClick.Invoke();

        Assert.That(panelRoot.activeSelf, Is.False);
    }

    /// <summary>
    /// "같은 스테이지 재시작(Restart Same Stage)" 버튼을 클릭하면:
    ///   - 게임 오버 패널(panelRoot)이 비활성화(activeSelf == false)되는지 확인
    ///
    /// 내부적으로 RestartStage() → Hide() 호출 흐름을 검증합니다.
    /// GameStateManager 싱글톤이 없으므로 실제 재시작 로직은 실행되지 않고 UI 동작만 테스트됩니다.
    /// </summary>
    [Test]
    public void RuntimeRestartButton_HidesPanelWhenClicked()
    {
        controller.Show();
        GameObject panelRoot = GetPrivateField<GameObject>(controller, "panelRoot");
        Button restartButton = GetPrivateField<Button>(controller, "button_RestartStage");

        restartButton.onClick.Invoke();

        Assert.That(panelRoot.activeSelf, Is.False);
    }

    /// <summary>
    /// 리플렉션을 이용해 private/[SerializeField] 필드 값을 가져오는 유틸리티 메서드입니다.
    /// panelRoot, button_ReturnToHub 등 인스펙터 전용 필드에 테스트에서 접근하기 위해 사용합니다.
    /// </summary>
    private static T GetPrivateField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
        return (T)field.GetValue(target);
    }
}
