using System.Collections;
using System.Collections.Generic;
using Global.Story;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정된 튜토리얼 전투를 실행하고 단계별 진행 조건을 적용합니다.
/// 튜토리얼 스테이지 진입 중에 생성되어 대사, 행동 가이드, 전투 이벤트 대기를 순서대로 처리합니다.
/// </summary>
public class TutorialRuntimeController : MonoBehaviour, IActionSelectionRule
{
    [SerializeField] private TutorialDefinition definition;
    [SerializeField] private BattleManager battleManager;

    private Unit currentPlayerUnit;
    private Unit currentEnemyUnit;
    private int currentStepIndex = -1;
    private bool isRunning;
    private bool isResolvingStep;
    private RectTransform highlightRect;
    private Image highlightImage;
    private RectTransform highlightTargetRect;
    private Canvas highlightCanvas;
    private Coroutine highlightPulseRoutine;

    public event System.Action<TutorialStepDefinition, int> OnStepChanged;
    public event System.Action OnTutorialCompleted;
    public event System.Action<string> OnActionRejected;

    /// <summary>
    /// 튜토리얼이 진행 중인지 반환합니다.
    /// </summary>
    public bool IsRunning => isRunning;

    /// <summary>
    /// 현재 활성화된 안내 단계를 반환합니다.
    /// </summary>
    public TutorialStepDefinition CurrentStep
    {
        get
        {
            if (!isRunning || definition == null || definition.steps == null)
                return null;

            if (currentStepIndex < 0 || currentStepIndex >= definition.steps.Count)
                return null;

            return definition.steps[currentStepIndex];
        }
    }

    /// <summary>
    /// 직렬화된 설정 데이터로 튜토리얼을 시작합니다.
    /// </summary>
    public void StartTutorial()
    {
        StartTutorial(definition);
    }

    /// <summary>
    /// 전달된 설정 데이터로 튜토리얼을 시작하고 고정 전투 구성을 준비합니다.
    /// </summary>
    public bool StartTutorial(TutorialDefinition tutorialDefinition)
    {
        if (tutorialDefinition == null || !tutorialDefinition.HasSteps)
        {
            Debug.LogWarning("[튜토리얼] 하나 이상의 안내 단계가 필요합니다.");
            return false;
        }

        definition = tutorialDefinition;
        battleManager = battleManager != null ? battleManager : BattleManager.Instance;

        if (battleManager == null)
        {
            Debug.LogWarning("[튜토리얼] BattleManager를 찾을 수 없습니다.");
            return false;
        }

        StopTutorial();
        isRunning = true;
        SubscribeBattleEvents();
        ActionSelectionPolicy.Register(this);
        ApplyFixedSetup();
        MoveToStep(0);
        Debug.Log("[튜토리얼] 튜토리얼 전투를 시작했습니다.");
        return true;
    }

    /// <summary>
    /// 튜토리얼 진행을 멈추고 연결된 런타임 훅을 정리합니다.
    /// </summary>
    public void StopTutorial()
    {
        UnsubscribeBattleEvents();
        ActionSelectionPolicy.Unregister(this);
        isRunning = false;
        isResolvingStep = false;
        currentStepIndex = -1;
        if (currentPlayerUnit != null)
            currentPlayerUnit.OnStatusChanged -= HandleCurrentPlayerStatusChanged;
        currentPlayerUnit = null;
        currentEnemyUnit = null;
        ClearHighlight();
    }

    /// <summary>
    /// 현재 안내 단계에서 행동을 계획 목록에 추가할 수 있는지 판단합니다.
    /// </summary>
    public bool CanEquipAction(Unit unit, DeckAction action)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null || unit == null || action == null || unit != currentPlayerUnit)
            return true;

        if (step.stepType != TutorialStepType.ActionGuide)
        {
            Debug.Log("[튜토리얼] 현재 안내 단계가 끝난 뒤 행동을 선택할 수 있습니다.");
            OnActionRejected?.Invoke(step.guideKey);
            return false;
        }

        if (step.guideActionType != TutorialGuideActionType.EquipAction)
        {
            Debug.Log("[튜토리얼] 현재 단계에서 안내하는 조작만 진행할 수 있습니다.");
            OnActionRejected?.Invoke(step.guideKey);
            return false;
        }

        bool accepted = step.AllowsAction(action.baseAction);
        if (!accepted)
        {
            Debug.Log("[튜토리얼] 현재 안내 단계에서 허용된 행동을 선택해야 합니다.");
            OnActionRejected?.Invoke(step.guideKey);
        }

        return accepted;
    }

    /// <summary>
    /// 현재 안내 단계에서 계획된 행동을 제거할 수 있는지 판단합니다.
    /// </summary>
    public bool CanUnequipAction(Unit unit, ActionInstance actionInstance)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null || unit != currentPlayerUnit)
            return true;

        if (step.stepType == TutorialStepType.ActionGuide && step.guideActionType != TutorialGuideActionType.UnequipAction)
        {
            Debug.Log("[튜토리얼] 현재 단계에서는 장착된 행동을 취소할 수 없습니다.");
            OnActionRejected?.Invoke(step.guideKey);
            return false;
        }

        return true;
    }

    /// <summary>
    /// 현재 안내 단계가 플레이어의 계획 행동 목록을 승인하는지 판단합니다.
    /// </summary>
    public bool CanConfirmPlayerAction(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null || playerUnit != currentPlayerUnit)
            return true;

        if (step.stepType != TutorialStepType.ActionGuide)
        {
            Debug.Log("[튜토리얼] 현재 안내 단계가 끝난 뒤 행동을 실행할 수 있습니다.");
            OnActionRejected?.Invoke(step.guideKey);
            return false;
        }

        if (step.guideActionType != TutorialGuideActionType.ConfirmTurn)
        {
            Debug.Log("[튜토리얼] 현재 단계에서 안내하는 조작을 먼저 완료해야 합니다.");
            OnActionRejected?.Invoke(step.guideKey);
            return false;
        }

        return true;

        /*
        bool accepted = step.IsPlanSatisfied(CreateCombinedPlayerPlan(playerUnit));
        if (!accepted)
        {
            Debug.Log("[튜토리얼] 안내 조건을 만족하는 행동 계획이 필요합니다.");
            OnActionRejected?.Invoke(step.guideKey);
        }

        return accepted;
        */
    }

    /// <summary>
    /// 행동 장착 직후 현재 단계의 요구 계획이 완성되었는지 확인합니다.
    /// </summary>
    public void OnActionEquipped(Unit unit, ActionInstance actionInstance)
    {
        if (unit != currentPlayerUnit)
            return;

        TutorialStepDefinition step = CurrentStep;
        if (step == null || step.stepType != TutorialStepType.ActionGuide || !step.advanceOnPlanSatisfied)
            return;

        if (IsCurrentPlanSatisfied(step))
            MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 설정된 플레이어, 적, 덱 데이터를 전투에 적용합니다.
    /// </summary>
    private void ApplyFixedSetup()
    {
        if (definition.replaceExistingAllies)
            battleManager.ClearAllies();

        if (definition.playerUnitData != null)
            battleManager.SpawnAlly(definition.playerUnitData);

        currentPlayerUnit = battleManager.field.allies.Count > 0
            ? battleManager.field.allies[0]
            : null;

        if (currentPlayerUnit != null && definition.overridePlayerDeck)
            ApplyFixedDeck(currentPlayerUnit);

        if (definition.initialEnemyData != null)
            battleManager.ChangeEnemy(definition.initialEnemyData, definition.startBattleImmediately);
    }

    /// <summary>
    /// 런타임 행동 목록을 설정된 튜토리얼 행동 목록으로 교체합니다.
    /// </summary>
    private void ApplyFixedDeck(Unit unit)
    {
        unit.attackActions.Clear();
        foreach (Action action in definition.fixedAttackActions)
        {
            if (action != null)
                unit.attackActions.Add(new DeckAction(action));
        }

        unit.defenseActions.Clear();
        foreach (Action action in definition.fixedDefenseActions)
        {
            if (action != null)
                unit.defenseActions.Add(new DeckAction(action));
        }
    }

    /// <summary>
    /// 튜토리얼 진행에 필요한 전투 이벤트를 구독합니다.
    /// </summary>
    private void SubscribeBattleEvents()
    {
        battleManager.OnPlayerActionRequest += HandlePlayerActionRequest;
        battleManager.OnPlayerActionCompleted += HandlePlayerActionCompleted;
        battleManager.OnBattleEnded += HandleBattleEnded;
        battleManager.OnUnitDied += HandleUnitDied;
        battleManager.OnActionExecuted += HandleActionExecuted;
        battleManager.OnTurnStarted += HandleTurnStarted;
    }

    /// <summary>
    /// 튜토리얼 진행에 사용한 전투 이벤트 구독을 해제합니다.
    /// </summary>
    private void UnsubscribeBattleEvents()
    {
        if (battleManager == null)
            return;

        battleManager.OnPlayerActionRequest -= HandlePlayerActionRequest;
        battleManager.OnPlayerActionCompleted -= HandlePlayerActionCompleted;
        battleManager.OnBattleEnded -= HandleBattleEnded;
        battleManager.OnUnitDied -= HandleUnitDied;
        battleManager.OnActionExecuted -= HandleActionExecuted;
        battleManager.OnTurnStarted -= HandleTurnStarted;
    }

    /// <summary>
    /// 최근 플레이어 행동 계획 요청 정보를 기록합니다.
    /// </summary>
    private void HandlePlayerActionRequest(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        if (currentPlayerUnit != null)
            currentPlayerUnit.OnStatusChanged -= HandleCurrentPlayerStatusChanged;

        currentPlayerUnit = playerUnit;
        currentEnemyUnit = enemyUnit;
        if (currentPlayerUnit != null)
            currentPlayerUnit.OnStatusChanged += HandleCurrentPlayerStatusChanged;
    }

    /// <summary>
    /// 승인된 플레이어 행동 계획이 완료된 뒤 안내 단계를 진행합니다.
    /// </summary>
    private void HandlePlayerActionCompleted()
    {
        if (currentPlayerUnit != null)
            currentPlayerUnit.OnStatusChanged -= HandleCurrentPlayerStatusChanged;

        TutorialStepDefinition step = CurrentStep;
        if (step == null || step.stepType != TutorialStepType.ActionGuide || !step.advanceOnValidConfirmation)
            return;

        MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 행동 계획이 준비되면 실행 확정 전에 다음 안내 단계로 이동할지 확인합니다.
    /// </summary>
    private void HandleCurrentPlayerStatusChanged()
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null || step.stepType != TutorialStepType.ActionGuide || !step.advanceOnPlanSatisfied)
            return;

        if (IsCurrentPlanSatisfied(step))
            MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 현재 플레이어 행동 계획이 단계 요구 조건을 만족하는지 반환합니다.
    /// </summary>
    private bool IsCurrentPlanSatisfied(TutorialStepDefinition step)
    {
        if (currentPlayerUnit == null)
            return false;

        return step.IsPlanSatisfied(CreateCombinedPlayerPlan(currentPlayerUnit));
    }

    /// <summary>
    /// 현재 플레이어의 공격 계획과 방어 계획을 하나의 목록으로 합쳐 반환합니다.
    /// </summary>
    private List<ActionInstance> CreateCombinedPlayerPlan(Unit playerUnit)
    {
        List<ActionInstance> combinedPlan = new List<ActionInstance>();

        if (playerUnit == null)
            return combinedPlan;

        combinedPlan.AddRange(playerUnit.plannedAttackActions);
        combinedPlan.AddRange(playerUnit.plannedDefenseActions);
        return combinedPlan;
    }

    /// <summary>
    /// 적 사망을 기다리는 단계에서 조건 충족 여부를 확인합니다.
    /// </summary>
    private void HandleUnitDied(Unit deadUnit)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null || step.stepType != TutorialStepType.BattleEventWait)
            return;

        if (step.waitCondition == TutorialBattleWaitCondition.EnemyDied && deadUnit != null && deadUnit.unitType == Unit.UnitType.Enemy)
            MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 전투 종료를 기다리는 단계에서 조건 충족 여부를 확인합니다.
    /// </summary>
    private void HandleBattleEnded(bool hasAlly, bool hasEnemy)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step != null && step.stepType == TutorialStepType.BattleEventWait && step.waitCondition == TutorialBattleWaitCondition.BattleEnded)
            MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 행동 실행을 기다리는 단계에서 조건 충족 여부를 확인합니다.
    /// </summary>
    private void HandleActionExecuted(Unit activeUnit, Unit targetUnit, ActionInstance actionInstance)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step != null && step.stepType == TutorialStepType.BattleEventWait && step.waitCondition == TutorialBattleWaitCondition.ActionExecuted)
            MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 턴 시작을 기다리는 단계에서 조건 충족 여부를 확인합니다.
    /// </summary>
    private void HandleTurnStarted(Unit activeUnit)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step != null && step.stepType == TutorialStepType.BattleEventWait && step.waitCondition == TutorialBattleWaitCondition.TurnStarted)
            MoveToStep(currentStepIndex + 1);
    }

    /// <summary>
    /// 지정된 안내 단계 인덱스로 이동합니다.
    /// </summary>
    private void MoveToStep(int stepIndex)
    {
        if (!isRunning || isResolvingStep)
            return;

        if (definition == null || definition.steps == null || stepIndex >= definition.steps.Count)
        {
            CompleteTutorial();
            return;
        }

        currentStepIndex = Mathf.Max(0, stepIndex);
        TutorialStepDefinition step = CurrentStep;
        Debug.Log($"[튜토리얼] 안내 단계 {currentStepIndex + 1}번을 시작했습니다.");
        ApplyStepHighlight(step);
        OnStepChanged?.Invoke(step, currentStepIndex);
        ResolveCurrentStep();
    }

    /// <summary>
    /// 현재 단계의 타입에 따라 즉시 실행 가능한 진행을 처리합니다.
    /// </summary>
    private void ResolveCurrentStep()
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null)
            return;

        switch (step.stepType)
        {
            case TutorialStepType.Dialogue:
                StartDialogueStep(step);
                break;
            case TutorialStepType.Complete:
                CompleteTutorial();
                break;
        }
    }

    /// <summary>
    /// 기존 JSON 대화 ID를 사용해 대사 단계를 실행합니다.
    /// </summary>
    private void StartDialogueStep(TutorialStepDefinition step)
    {
        if (ConversationManager.Instance == null)
        {
            Debug.LogWarning("[튜토리얼] ConversationManager를 찾을 수 없어 대사 단계를 넘깁니다.");
            MoveToNextStepSafely();
            return;
        }

        if (string.IsNullOrWhiteSpace(step.conversationID))
        {
            Debug.LogWarning("[튜토리얼] 대사 단계에 conversationID가 설정되어 있지 않습니다.");
            MoveToNextStepSafely();
            return;
        }

        Debug.Log($"[튜토리얼] 대사 시작: {step.conversationID}");
        ConversationManager.Instance.StartConversation(step.conversationID, MoveToNextStepSafely);
    }

    /// <summary>
    /// 현재 단계 처리 중 재진입을 막으며 다음 단계로 이동합니다.
    /// </summary>
    private void MoveToNextStepSafely()
    {
        if (!isRunning)
            return;

        isResolvingStep = true;
        int nextStepIndex = currentStepIndex + 1;
        isResolvingStep = false;
        MoveToStep(nextStepIndex);
    }

    /// <summary>
    /// 튜토리얼을 완료하고 활성 런타임 훅을 정리합니다.
    /// </summary>
    private void CompleteTutorial()
    {
        bool wasRunning = isRunning;
        ClearHighlight();
        StopTutorial();

        if (wasRunning)
        {
            Debug.Log("[튜토리얼] 튜토리얼 진행을 완료했습니다.");
            OnTutorialCompleted?.Invoke();
        }
    }

    /// <summary>
    /// 컴포넌트가 씬에서 해제될 때 런타임 훅을 정리합니다.
    /// </summary>
    private void OnDestroy()
    {
        StopTutorial();
    }

    /// <summary>
    /// 현재 단계에 설정된 UI 하이라이트를 적용합니다.
    /// </summary>
    private void ApplyStepHighlight(TutorialStepDefinition step)
    {
        ClearHighlight();

        if (step == null || string.IsNullOrWhiteSpace(step.highlightTargetKey))
            return;

        RectTransform targetRect = FindHighlightTarget(step.highlightTargetKey);
        if (targetRect == null)
        {
            Debug.LogWarning($"[튜토리얼] 하이라이트 대상을 찾을 수 없습니다: {step.highlightTargetKey}");
            return;
        }

        CreateHighlight(targetRect);
        highlightPulseRoutine = StartCoroutine(PulseHighlight());
        Debug.Log($"[튜토리얼] UI 하이라이트 표시: {step.highlightTargetKey}");
    }

    /// <summary>
    /// 현재 표시 중인 UI 하이라이트를 정리합니다.
    /// </summary>
    private void ClearHighlight()
    {
        if (highlightPulseRoutine != null)
        {
            StopCoroutine(highlightPulseRoutine);
            highlightPulseRoutine = null;
        }

        if (highlightRect != null)
        {
            Destroy(highlightRect.gameObject);
            highlightRect = null;
            highlightImage = null;
            highlightTargetRect = null;
        }
    }

    /// <summary>
    /// 이름이 일치하는 UI RectTransform을 찾아 하이라이트 대상으로 반환합니다.
    /// </summary>
    private RectTransform FindHighlightTarget(string targetKey)
    {
        RectTransform[] rectTransforms = FindObjectsByType<RectTransform>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < rectTransforms.Length; i++)
        {
            if (rectTransforms[i] != null && rectTransforms[i].name == targetKey)
                return rectTransforms[i];
        }

        return null;
    }

    /// <summary>
    /// 대상 UI 영역 위에 빛나는 하이라이트 이미지를 생성합니다.
    /// </summary>
    private void CreateHighlight(RectTransform targetRect)
    {
        Canvas rootCanvas = targetRect.GetComponentInParent<Canvas>();
        if (rootCanvas == null)
        {
            Debug.LogWarning("[튜토리얼] 하이라이트 대상의 Canvas를 찾을 수 없습니다.");
            return;
        }

        highlightTargetRect = targetRect;
        highlightCanvas = rootCanvas;

        GameObject highlightObject = new GameObject("Tutorial UI Highlight");
        highlightObject.transform.SetParent(rootCanvas.transform, false);

        highlightRect = highlightObject.AddComponent<RectTransform>();
        highlightRect.anchorMin = new Vector2(0.5f, 0.5f);
        highlightRect.anchorMax = new Vector2(0.5f, 0.5f);
        highlightRect.pivot = targetRect.pivot;
        highlightRect.SetAsLastSibling();

        highlightImage = highlightObject.AddComponent<Image>();
        highlightImage.raycastTarget = false;
        highlightImage.color = new Color(1f, 0.88f, 0.1f, 0.35f);
        UpdateHighlightTransform();
    }

    /// <summary>
    /// 하이라이트 이미지의 투명도를 반복적으로 바꾸어 빛나는 효과를 만듭니다.
    /// </summary>
    private IEnumerator PulseHighlight()
    {
        while (highlightImage != null)
        {
            UpdateHighlightTransform();
            float alpha = Mathf.Lerp(0.18f, 0.55f, (Mathf.Sin(Time.unscaledTime * 3.5f) + 1f) * 0.5f);
            highlightImage.color = new Color(1f, 0.88f, 0.1f, alpha);
            yield return null;
        }
    }

    /// <summary>
    /// 하이라이트를 최상위 Canvas에 유지하면서 대상 UI 위치와 크기를 따라가게 합니다.
    /// </summary>
    private void UpdateHighlightTransform()
    {
        if (highlightRect == null || highlightTargetRect == null || highlightCanvas == null)
            return;

        RectTransform canvasRect = highlightCanvas.transform as RectTransform;
        if (canvasRect == null)
            return;

        Vector3[] worldCorners = new Vector3[4];
        highlightTargetRect.GetWorldCorners(worldCorners);

        Camera eventCamera = highlightCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : highlightCanvas.worldCamera;

        Vector2 min = Vector2.zero;
        Vector2 max = Vector2.zero;
        for (int i = 0; i < worldCorners.Length; i++)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                RectTransformUtility.WorldToScreenPoint(eventCamera, worldCorners[i]),
                eventCamera,
                out Vector2 localPoint);

            if (i == 0)
            {
                min = localPoint;
                max = localPoint;
            }
            else
            {
                min = Vector2.Min(min, localPoint);
                max = Vector2.Max(max, localPoint);
            }
        }

        Vector2 size = max - min + new Vector2(24f, 24f);
        highlightRect.anchoredPosition = (min + max) * 0.5f;
        highlightRect.sizeDelta = size;
        highlightRect.SetAsLastSibling();
    }
}
