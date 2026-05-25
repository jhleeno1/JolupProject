using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 비주얼 재생 중 예정 행동 UI에 현재 실행 흐름을 표시합니다.
/// </summary>
public class BattlePlannedActionVisualController : MonoBehaviour
{
    /// <summary>
    /// 비주얼 재생 이벤트를 제공하는 매니저 참조입니다.
    /// </summary>
    private BattleVisualManager visualManager;

    /// <summary>
    /// 비주얼 매니저 이벤트 구독 여부입니다.
    /// </summary>
    private bool isVisualManagerBound;

    /// <summary>
    /// 초기화 완료 여부입니다.
    /// </summary>
    private bool isInitialized;

    /// <summary>
    /// 비주얼 매니저 연결 대기 코루틴 참조입니다.
    /// </summary>
    private Coroutine bindVisualManagerRoutine;

    /// <summary>
    /// 예정 행동 비주얼 표시 흐름의 진단 로그 출력 여부입니다.
    /// </summary>
    [SerializeField] private bool logVisualStateChanges = true;

    /// <summary>
    /// 비주얼 재생 중 실행 완료 상태로 표시할 예정 행동 집합입니다.
    /// </summary>
    private readonly HashSet<ActionInstance> completedActions = new HashSet<ActionInstance>();

    /// <summary>
    /// 현재 공방 사이클에서 실행 중으로 표시한 예정 행동 집합입니다.
    /// </summary>
    private readonly HashSet<ActionInstance> currentCycleActions = new HashSet<ActionInstance>();

    /// <summary>
    /// 공방 사이클 완료 표시를 지연하는 코루틴 참조입니다.
    /// </summary>
    private Coroutine completeCycleRoutine;

    /// <summary>
    /// 예정 행동 비주얼 표시를 위한 이벤트 구독과 초기 상태 설정을 수행합니다.
    /// </summary>
    public void Initialize()
    {
        if (isInitialized)
            return;

        isInitialized = true;

        if (BattleManager.Instance != null)
            BindVisualManager(BattleManager.Instance.VisualManager);

        if (!isVisualManagerBound)
            bindVisualManagerRoutine = StartCoroutine(BindVisualManagerWhenReady());
    }

    /// <summary>
    /// 컴포넌트가 제거될 때 등록된 이벤트 구독을 해제합니다.
    /// </summary>
    private void OnDestroy()
    {
        UnbindVisualManager();
    }

    /// <summary>
    /// 비주얼 매니저가 준비되는 시점에 맞춰 이벤트를 연결합니다.
    /// </summary>
    private IEnumerator BindVisualManagerWhenReady()
    {
        while (!isVisualManagerBound)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.VisualManager != null)
            {
                BindVisualManager(BattleManager.Instance.VisualManager);
                bindVisualManagerRoutine = null;
                yield break;
            }

            yield return null;
        }

        bindVisualManagerRoutine = null;
    }

    /// <summary>
    /// 전달받은 비주얼 매니저의 상태 이벤트를 구독합니다.
    /// </summary>
    /// <param name="newVisualManager">상태 이벤트를 제공하는 비주얼 매니저입니다.</param>
    private void BindVisualManager(BattleVisualManager newVisualManager)
    {
        if (newVisualManager == null || visualManager == newVisualManager)
            return;

        UnbindVisualManager();

        visualManager = newVisualManager;
        visualManager.OnVisualsStarted += HandleVisualsStarted;
        visualManager.OnVisualStatusUpdate += HandleVisualStatusUpdate;
        visualManager.OnVisualsEnded += HandleVisualsEnded;
        isVisualManagerBound = true;
        WriteLog("비주얼 매니저 연결 완료");
    }

    /// <summary>
    /// 현재 연결된 비주얼 매니저의 상태 이벤트 구독을 해제합니다.
    /// </summary>
    private void UnbindVisualManager()
    {
        if (visualManager != null)
        {
            visualManager.OnVisualsStarted -= HandleVisualsStarted;
            visualManager.OnVisualStatusUpdate -= HandleVisualStatusUpdate;
            visualManager.OnVisualsEnded -= HandleVisualsEnded;
        }

        visualManager = null;
        isVisualManagerBound = false;

        if (bindVisualManagerRoutine != null)
        {
            StopCoroutine(bindVisualManagerRoutine);
            bindVisualManagerRoutine = null;
        }

        StopCompleteCycleRoutine();
    }

    /// <summary>
    /// 비주얼 재생 시작에 맞춰 예정 행동 버튼을 대기 상태로 표시합니다.
    /// </summary>
    private void HandleVisualsStarted()
    {
        completedActions.Clear();
        currentCycleActions.Clear();
        StopCompleteCycleRoutine();
        ApplyWaitingStateToAllButtons();
        WriteLog($"비주얼 시작: 버튼 {CountPlannedActionButtons()}개");
    }

    /// <summary>
    /// 비주얼 이벤트에 맞춰 현재 실행 중인 예정 행동 버튼을 갱신합니다.
    /// </summary>
    /// <param name="evt">현재 재생 중인 비주얼 이벤트입니다.</param>
    private void HandleVisualStatusUpdate(VisualEvent evt)
    {
        if (evt == null)
            return;

        if (evt.type == VisualEventType.ActionCycleEnd)
        {
            ScheduleCompleteCurrentCycleActions();
            return;
        }

        if ((evt.type == VisualEventType.Attack || evt.type == VisualEventType.Defend) && evt.actionInstance != null)
        {
            WriteLog($"현재 행동 표시: {evt.type}");
            FocusAction(evt.actionInstance);
        }
    }

    /// <summary>
    /// 비주얼 재생 종료에 맞춰 예정 행동 UI를 정리합니다.
    /// </summary>
    private void HandleVisualsEnded()
    {
        ResetAllButtonStates();
        StopCompleteCycleRoutine();

        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.ClearVSInfoUI();

        completedActions.Clear();
        currentCycleActions.Clear();
        WriteLog("비주얼 종료");
    }

    /// <summary>
    /// 지정된 예정 행동을 현재 실행 중인 상태로 표시합니다.
    /// </summary>
    /// <param name="actionInstance">현재 실행 중으로 표시할 예정 행동입니다.</param>
    private void FocusAction(ActionInstance actionInstance)
    {
        currentCycleActions.Add(actionInstance);

        foreach (PlannedActionButton button in EnumeratePlannedActionButtons())
        {
            if (button == null)
                continue;

            ActionInstance buttonAction = button.CurrentActionInstance;
            if (buttonAction != null && currentCycleActions.Contains(buttonAction))
            {
                button.SetVisualState(PlannedActionButton.VisualState.Current);
                WriteLog("현재 행동 버튼 일치");
            }
            else if (buttonAction != null && completedActions.Contains(buttonAction))
                button.SetVisualState(PlannedActionButton.VisualState.Completed);
            else
                button.SetVisualState(PlannedActionButton.VisualState.Waiting);
        }
    }

    /// <summary>
    /// 현재 공방 사이클에서 표시한 예정 행동을 완료 상태로 전환합니다.
    /// </summary>
    private void CompleteCurrentCycleActions()
    {
        foreach (ActionInstance actionInstance in currentCycleActions)
            completedActions.Add(actionInstance);

        currentCycleActions.Clear();
        ApplyCompletedAndWaitingStates();
    }

    /// <summary>
    /// 공방 사이클 표시 완료 처리를 비주얼 지연 시간 이후로 예약합니다.
    /// </summary>
    private void ScheduleCompleteCurrentCycleActions()
    {
        StopCompleteCycleRoutine();
        completeCycleRoutine = StartCoroutine(CompleteCurrentCycleActionsAfterDelay());
    }

    /// <summary>
    /// 비주얼 매니저의 공방 사이클 지연 시간이 지난 뒤 현재 행동을 완료 상태로 전환합니다.
    /// </summary>
    private IEnumerator CompleteCurrentCycleActionsAfterDelay()
    {
        float delay = visualManager != null ? visualManager.actionCycleDelay : 0f;
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        CompleteCurrentCycleActions();
        completeCycleRoutine = null;
    }

    /// <summary>
    /// 예약된 공방 사이클 완료 표시 처리를 정지합니다.
    /// </summary>
    private void StopCompleteCycleRoutine()
    {
        if (completeCycleRoutine == null)
            return;

        StopCoroutine(completeCycleRoutine);
        completeCycleRoutine = null;
    }

    /// <summary>
    /// 모든 예정 행동 버튼을 대기 상태로 표시합니다.
    /// </summary>
    private void ApplyWaitingStateToAllButtons()
    {
        foreach (PlannedActionButton button in EnumeratePlannedActionButtons())
        {
            if (button != null)
                button.SetVisualState(PlannedActionButton.VisualState.Waiting);
        }
    }

    /// <summary>
    /// 실행 완료 상태와 대기 상태를 예정 행동 버튼 전체에 반영합니다.
    /// </summary>
    private void ApplyCompletedAndWaitingStates()
    {
        foreach (PlannedActionButton button in EnumeratePlannedActionButtons())
        {
            if (button == null)
                continue;

            ActionInstance actionInstance = button.CurrentActionInstance;
            PlannedActionButton.VisualState state = actionInstance != null && completedActions.Contains(actionInstance)
                ? PlannedActionButton.VisualState.Completed
                : PlannedActionButton.VisualState.Waiting;

            button.SetVisualState(state);
        }
    }

    /// <summary>
    /// 모든 예정 행동 버튼을 기본 상태로 되돌립니다.
    /// </summary>
    private void ResetAllButtonStates()
    {
        foreach (PlannedActionButton button in EnumeratePlannedActionButtons())
        {
            if (button != null)
                button.SetVisualState(PlannedActionButton.VisualState.Default);
        }
    }

    /// <summary>
    /// 현재 전투 UI에 표시 중인 예정 행동 버튼을 순회합니다.
    /// </summary>
    /// <returns>플레이어와 적의 예정 행동 버튼 목록입니다.</returns>
    private IEnumerable<PlannedActionButton> EnumeratePlannedActionButtons()
    {
        if (BattleUIManager.Instance == null)
            yield break;

        foreach (PlannedActionButton button in BattleUIManager.Instance.PlayerPlannedActionButtons)
            yield return button;

        foreach (PlannedActionButton button in BattleUIManager.Instance.EnemyPlannedActionButtons)
            yield return button;
    }

    /// <summary>
    /// 현재 전투 UI에 표시 중인 예정 행동 버튼 수를 반환합니다.
    /// </summary>
    /// <returns>플레이어와 적의 예정 행동 버튼 수입니다.</returns>
    private int CountPlannedActionButtons()
    {
        int count = 0;
        foreach (PlannedActionButton button in EnumeratePlannedActionButtons())
        {
            if (button != null)
                count++;
        }

        return count;
    }

    /// <summary>
    /// 예정 행동 비주얼 표시 흐름의 진단 로그를 출력합니다.
    /// </summary>
    /// <param name="message">출력할 메시지입니다.</param>
    private void WriteLog(string message)
    {
        if (logVisualStateChanges)
            Debug.Log($"[BattlePlannedActionVisualController] {message}", this);
    }
}
