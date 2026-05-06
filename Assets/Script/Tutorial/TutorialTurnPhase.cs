using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 이전 튜토리얼 데이터와 프로젝트 파일 참조를 유지하기 위한 호환 타입입니다.
/// 현재 튜토리얼 진행 조건은 행동 단계의 허용 행동 목록을 기준으로 판단합니다.
/// </summary>
public enum TutorialTurnPhase
{
    Any,
    Attack,
    Defense
}

/// <summary>
/// 튜토리얼 단계가 수행할 진행 방식을 구분합니다.
/// </summary>
public enum TutorialStepType
{
    Dialogue,
    ActionGuide,
    BattleEventWait,
    Complete
}

/// <summary>
/// 튜토리얼이 전투 흐름에서 기다릴 수 있는 이벤트 조건을 구분합니다.
/// </summary>
public enum TutorialBattleWaitCondition
{
    EnemyDied,
    BattleEnded,
    ActionExecuted,
    TurnStarted
}

/// <summary>
/// 행동 가이드 단계에서 플레이어에게 유도할 조작 종류를 구분합니다.
/// </summary>
public enum TutorialGuideActionType
{
    EquipAction,
    UnequipAction,
    ConfirmTurn
}

/// <summary>
/// 튜토리얼의 한 진행 단계를 정의합니다.
/// 대사, 행동 가이드, 전투 이벤트 대기, 완료 단계를 하나의 목록에서 순서대로 구성합니다.
/// </summary>
[System.Serializable]
public class TutorialStepDefinition
{
    [Tooltip("이 단계가 수행할 튜토리얼 진행 방식입니다.")]
    public TutorialStepType stepType = TutorialStepType.ActionGuide;

    [Tooltip("외부 표시 계층 또는 대사 호출에 사용할 키입니다.")]
    public string guideKey;

    [Tooltip("이 단계에서 빛나게 표시할 UI 대상 키입니다.")]
    public string highlightTargetKey;

    [Tooltip("행동 가이드 단계에서 유도할 플레이어 조작입니다.")]
    public TutorialGuideActionType guideActionType = TutorialGuideActionType.EquipAction;

    [Tooltip("대사 단계에서 실행할 기존 JSON 대화 ID입니다.")]
    public string conversationID;

    [Tooltip("전투 이벤트 대기 단계에서 기다릴 이벤트 종류입니다.")]
    public TutorialBattleWaitCondition waitCondition = TutorialBattleWaitCondition.EnemyDied;

    [Tooltip("행동 제한이 켜졌을 때 선택을 허용할 행동 목록입니다.")]
    public List<Action> allowedActions = new List<Action>();

    [Tooltip("선택 가능한 행동을 허용 목록으로 제한합니다.")]
    public bool restrictActionsToAllowed;

    [Tooltip("실행 확정 전에 계획되어야 하는 행동 목록입니다.")]
    public List<Action> requiredPlannedActions = new List<Action>();

    [Tooltip("필수 행동 목록과 실제 계획 목록의 순서를 비교합니다.")]
    public bool requireExactOrder = true;

    [Tooltip("실행 확정에 필요한 최소 계획 행동 수입니다.")]
    public int minimumPlannedActionCount = -1;

    [Tooltip("실행 확정에 허용되는 최대 계획 행동 수입니다.")]
    public int maximumPlannedActionCount = -1;

    [Tooltip("현재 계획이 승인된 뒤 다음 안내 단계로 이동합니다.")]
    public bool advanceOnValidConfirmation = true;

    [Tooltip("필수 행동 계획이 준비되면 실행 확정 전에 다음 안내 단계로 이동합니다.")]
    public bool advanceOnPlanSatisfied;

    /// <summary>
    /// 전달된 행동이 현재 단계의 허용 조건에 맞는지 판단합니다.
    /// </summary>
    public bool AllowsAction(Action action)
    {
        if (stepType != TutorialStepType.ActionGuide)
            return false;

        if (guideActionType != TutorialGuideActionType.EquipAction)
            return false;

        if (!restrictActionsToAllowed)
            return true;

        if (action == null)
            return false;

        return allowedActions.Contains(action);
    }

    /// <summary>
    /// 계획된 행동 목록이 현재 단계의 요구 조건을 만족하는지 판단합니다.
    /// </summary>
    public bool IsPlanSatisfied(List<ActionInstance> plannedActions)
    {
        if (stepType != TutorialStepType.ActionGuide)
            return false;

        int plannedCount = plannedActions != null ? plannedActions.Count : 0;

        if (minimumPlannedActionCount >= 0 && plannedCount < minimumPlannedActionCount)
            return false;

        if (maximumPlannedActionCount >= 0 && plannedCount > maximumPlannedActionCount)
            return false;

        if (requiredPlannedActions == null || requiredPlannedActions.Count == 0)
            return true;

        if (plannedActions == null || plannedActions.Count < requiredPlannedActions.Count)
            return false;

        return requireExactOrder
            ? MatchesRequiredOrder(plannedActions)
            : ContainsRequiredActions(plannedActions);
    }

    /// <summary>
    /// 필수 행동 목록과 계획 행동 목록을 같은 순서로 비교합니다.
    /// </summary>
    private bool MatchesRequiredOrder(List<ActionInstance> plannedActions)
    {
        for (int i = 0; i < requiredPlannedActions.Count; i++)
        {
            if (plannedActions[i] == null || plannedActions[i].baseAction != requiredPlannedActions[i])
                return false;
        }

        return true;
    }

    /// <summary>
    /// 필수 행동들이 계획 행동 목록에 포함되어 있는지 확인합니다.
    /// </summary>
    private bool ContainsRequiredActions(List<ActionInstance> plannedActions)
    {
        foreach (Action requiredAction in requiredPlannedActions)
        {
            bool found = false;

            foreach (ActionInstance plannedAction in plannedActions)
            {
                if (plannedAction != null && plannedAction.baseAction == requiredAction)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return false;
        }

        return true;
    }
}
