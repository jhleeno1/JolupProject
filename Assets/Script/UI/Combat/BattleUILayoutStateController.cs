using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 전투 UI 배치가 사용할 상위 상태입니다.
/// </summary>
public enum BattleUIState
{
    /// <summary>
    /// 플레이어가 행동을 선택하는 상태입니다.
    /// </summary>
    ActionSelection,

    /// <summary>
    /// 전투 결과 비주얼을 재생하는 상태입니다.
    /// </summary>
    VisualPlayback
}

/// <summary>
/// 전투 진행 상태에 따라 등록된 UI 대상의 레이아웃과 표시 값을 전환합니다.
/// </summary>
public class BattleUILayoutStateController : MonoBehaviour
{
    /// <summary>
    /// 하나의 UI 대상이 상태별로 사용할 위치와 표시 값을 보관합니다.
    /// </summary>
    [System.Serializable]
    public class TargetState
    {
        /// <summary>
        /// 상태 전환을 적용할 UI RectTransform입니다.
        /// </summary>
        public RectTransform target;

        /// <summary>
        /// 투명도 전환을 적용할 CanvasGroup입니다.
        /// </summary>
        public CanvasGroup canvasGroup;

        /// <summary>
        /// 상태 진입 시 Trigger를 전달할 Animator입니다.
        /// </summary>
        public Animator animator;

        /// <summary>
        /// 행동 선택 상태에서 사용할 UI 설정입니다.
        /// </summary>
        public StatePose actionSelection = new StatePose();

        /// <summary>
        /// 비주얼 재생 상태에서 사용할 UI 설정입니다.
        /// </summary>
        public StatePose visualPlayback = new StatePose();
    }

    /// <summary>
    /// UI 대상 하나가 특정 상태에서 사용할 설정입니다.
    /// </summary>
    [System.Serializable]
    public class StatePose
    {
        /// <summary>
        /// 이 상태 설정의 적용 여부입니다.
        /// </summary>
        public bool isEnabled = true;

        /// <summary>
        /// RectTransform의 목표 앵커 위치입니다.
        /// </summary>
        public Vector2 anchoredPosition;

        /// <summary>
        /// 대상 GameObject의 표시 상태입니다.
        /// </summary>
        public bool isActive = true;

        /// <summary>
        /// CanvasGroup에 적용할 투명도입니다.
        /// </summary>
        [Range(0f, 1f)]
        public float alpha = 1f;

        /// <summary>
        /// 상태 전환에 사용할 시간입니다.
        /// </summary>
        [Min(0f)]
        public float transitionDuration = 0.25f;

        /// <summary>
        /// 상태 진입 시 Animator에 전달할 Trigger 이름입니다.
        /// </summary>
        public string animatorTrigger;
    }

    /// <summary>
    /// 상태 전환을 적용할 UI 대상 목록입니다.
    /// </summary>
    [SerializeField] private TargetState[] targets;

    /// <summary>
    /// 상태 전환 로그 출력 여부입니다.
    /// </summary>
    [SerializeField] private bool logStateChanges = true;

    /// <summary>
    /// 현재 적용 중인 UI 상태입니다.
    /// </summary>
    private BattleUIState currentState = BattleUIState.ActionSelection;

    /// <summary>
    /// 초기화 완료 여부입니다.
    /// </summary>
    private bool isInitialized;

    /// <summary>
    /// 전투 비주얼 상태 이벤트를 전달하는 매니저 참조입니다.
    /// </summary>
    private BattleVisualManager visualManager;

    /// <summary>
    /// 비주얼 매니저 이벤트 구독 여부입니다.
    /// </summary>
    private bool isVisualManagerBound;

    /// <summary>
    /// 비주얼 매니저 연결 대기 코루틴 참조입니다.
    /// </summary>
    private Coroutine bindVisualManagerRoutine;

    /// <summary>
    /// 전투 UI 상태 전환에 필요한 이벤트 구독과 초기 상태 적용을 수행합니다.
    /// </summary>
    public void Initialize()
    {
        if (isInitialized)
            return;

        isInitialized = true;

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnPlayerActionRequest += HandlePlayerActionRequest;
            BindVisualManager(BattleManager.Instance.VisualManager);
        }

        if (!isVisualManagerBound)
            bindVisualManagerRoutine = StartCoroutine(BindVisualManagerWhenReady());

        ApplyState(BattleUIState.ActionSelection, true);
        WriteLog("초기화 완료");
    }

    /// <summary>
    /// 컴포넌트가 제거될 때 등록된 이벤트 구독을 해제합니다.
    /// </summary>
    private void OnDestroy()
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.OnPlayerActionRequest -= HandlePlayerActionRequest;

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
            visualManager.OnVisualsEnded -= HandleVisualsEnded;
        }

        visualManager = null;
        isVisualManagerBound = false;

        if (bindVisualManagerRoutine != null)
        {
            StopCoroutine(bindVisualManagerRoutine);
            bindVisualManagerRoutine = null;
        }
    }

    /// <summary>
    /// 플레이어 행동 선택 요청에 맞춰 행동 선택 UI 상태를 적용합니다.
    /// </summary>
    /// <param name="playerUnit">행동을 선택할 플레이어 유닛입니다.</param>
    /// <param name="enemyUnit">상대 유닛입니다.</param>
    /// <param name="isAttackTurn">공격 턴 여부입니다.</param>
    private void HandlePlayerActionRequest(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        BindVisualManager(BattleManager.Instance != null ? BattleManager.Instance.VisualManager : null);
        ApplyState(BattleUIState.ActionSelection, false);
    }

    /// <summary>
    /// 비주얼 재생 시작에 맞춰 비주얼 재생 UI 상태를 적용합니다.
    /// </summary>
    private void HandleVisualsStarted()
    {
        ApplyState(BattleUIState.VisualPlayback, false);
    }

    /// <summary>
    /// 비주얼 재생 종료에 맞춰 행동 선택 UI 상태를 적용합니다.
    /// </summary>
    private void HandleVisualsEnded()
    {
        ApplyState(BattleUIState.ActionSelection, false);
    }

    /// <summary>
    /// 지정된 UI 상태를 등록된 모든 대상에 적용합니다.
    /// </summary>
    /// <param name="state">적용할 UI 상태입니다.</param>
    /// <param name="force">현재 상태와 같아도 적용할지 나타내는 값입니다.</param>
    private void ApplyState(BattleUIState state, bool force)
    {
        if (!force && currentState == state)
            return;

        currentState = state;
        WriteLog($"상태 적용: {state}");

        if (targets == null)
            return;

        foreach (TargetState targetState in targets)
            ApplyTargetState(targetState, state);
    }

    /// <summary>
    /// 하나의 UI 대상에 지정된 상태 설정을 적용합니다.
    /// </summary>
    /// <param name="targetState">적용할 UI 대상 설정입니다.</param>
    /// <param name="state">적용할 UI 상태입니다.</param>
    private void ApplyTargetState(TargetState targetState, BattleUIState state)
    {
        if (targetState == null || targetState.target == null)
            return;

        StatePose pose = ResolvePose(targetState, state);
        if (pose == null || !pose.isEnabled)
            return;

        targetState.target.gameObject.SetActive(pose.isActive);
        if (!pose.isActive)
            return;

        targetState.target.DOKill();
        targetState.target.DOAnchorPos(pose.anchoredPosition, pose.transitionDuration).SetEase(Ease.OutCubic);

        if (targetState.canvasGroup != null)
        {
            targetState.canvasGroup.DOKill();
            targetState.canvasGroup.DOFade(pose.alpha, pose.transitionDuration).SetEase(Ease.OutCubic);
        }

        if (targetState.animator != null && !string.IsNullOrWhiteSpace(pose.animatorTrigger))
            targetState.animator.SetTrigger(pose.animatorTrigger);
    }

    /// <summary>
    /// UI 상태에 대응하는 대상 설정을 반환합니다.
    /// </summary>
    /// <param name="targetState">상태 설정을 보유한 대상입니다.</param>
    /// <param name="state">조회할 UI 상태입니다.</param>
    /// <returns>상태에 맞는 UI 설정입니다.</returns>
    private StatePose ResolvePose(TargetState targetState, BattleUIState state)
    {
        return state == BattleUIState.VisualPlayback
            ? targetState.visualPlayback
            : targetState.actionSelection;
    }

    /// <summary>
    /// 상태 전환 진단 로그를 출력합니다.
    /// </summary>
    /// <param name="message">출력할 메시지입니다.</param>
    private void WriteLog(string message)
    {
        if (logStateChanges)
            Debug.Log($"[BattleUILayoutStateController] {message}", this);
    }
}
