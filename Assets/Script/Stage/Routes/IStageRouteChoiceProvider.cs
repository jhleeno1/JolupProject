using System.Collections.Generic;

/// <summary>
/// 외부 선택 입력이 필요한 경로 제공자가 선택 기능을 노출하는 확장 계약입니다.
/// </summary>
public interface IStageRouteChoiceProvider
{
    /// <summary>
    /// 현재 선택 가능한 경로 선택지를 반환합니다.
    /// </summary>
    IReadOnlyList<StageRouteChoice> GetAvailableChoices();

    /// <summary>
    /// 선택지 입력을 적용하고 다음 진행 결과를 반환합니다.
    /// </summary>
    StageRouteProgressResult ChooseRoute(string choiceId);
}
