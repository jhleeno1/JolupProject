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
        RestoreDialogueLayout();
    }

    /// <summary>
    /// 현재 안내 단계에서 행동을 계획 목록에 추가할 수 있는지 판단합니다.
    /// </summary>
    public bool CanEquipAction(Unit unit, DeckAction action)
    {
        TutorialStepDefinition step = CurrentStep;
        if (step == null || unit == null || action == null || unit != currentPlayerUnit)
            return true;

        // 전투 이벤트를 기다리는 단계(예: 적 처치까지 자유 전투)에서는 조작을 막지 않습니다.
        if (step.stepType == TutorialStepType.BattleEventWait)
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

        if (step.stepType == TutorialStepType.BattleEventWait)
            return true;

        if (step.stepType != TutorialStepType.ActionGuide)
        {
            Debug.Log("[튜토리얼] 현재 안내 단계가 끝난 뒤 행동을 실행할 수 있습니다.");
            OnActionRejected?.Invoke(step.guideKey);
            return false;
        }

        if (step.guideActionType == TutorialGuideActionType.ConfirmTurn)
            return true;

        bool accepted = IsCurrentPlanSatisfied(step);
        if (!accepted)
        {
            Debug.Log("[튜토리얼] 안내 조건을 만족하는 행동 계획이 필요합니다.");
            OnActionRejected?.Invoke(step.guideKey);
        }

        return accepted;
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
        ApplyDialogueLayoutForHighlight();
        ConversationManager.Instance.StartConversation(step.conversationID, () =>
        {
            RestoreDialogueLayout();
            MoveToNextStepSafely();
        });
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

    // ------------------------------------------------------------------ 하이라이트
    // 강조 표시는 대사창보다 위에 그려지는 별도 캔버스에 '빛나는 테두리'로 그립니다.
    // (대상 UI 위를 반투명 노란 판으로 덮으면 대사창의 어두운 배경 아래에 깔리거나 내용을 가렸습니다)

    private const int HighlightSortingOrder = 1000;
    private const float HighlightPadding = 10f;
    private const float HighlightThickness = 4f;

    private readonly List<RectTransform> highlightTargets = new List<RectTransform>();
    private Canvas highlightOverlayCanvas;
    private Image[] highlightEdges;

    // 대사창 배치 조정(강조 대상이 화면 아래쪽이면 대사창을 위로 올리고 배경 어둡기를 낮춤)
    private RectTransform movedDialogueParent;
    private Vector2 savedDialogueParentPosition;
    private Image dimmedBackground;
    private float savedBackgroundAlpha;

    /// <summary>
    /// 현재 단계에 설정된 UI 하이라이트를 적용합니다.
    /// highlightTargetKey 는 오브젝트 이름 또는 '부모 이름/자식 경로' 이며, '|' 로 여러 대상을 묶을 수 있습니다.
    /// </summary>
    private void ApplyStepHighlight(TutorialStepDefinition step)
    {
        ClearHighlight();

        if (step == null || string.IsNullOrWhiteSpace(step.highlightTargetKey))
            return;

        foreach (string rawKey in step.highlightTargetKey.Split('|'))
        {
            string key = rawKey.Trim();
            if (key.Length == 0)
                continue;

            RectTransform target = FindHighlightTarget(key);
            if (target != null)
                highlightTargets.Add(target);
            else
                Debug.LogWarning($"[튜토리얼] 하이라이트 대상을 찾을 수 없습니다: {key}");
        }

        if (highlightTargets.Count == 0)
            return;

        CreateHighlight();
        highlightPulseRoutine = StartCoroutine(PulseHighlight());
        Debug.Log($"[튜토리얼] UI 하이라이트 표시: {step.highlightTargetKey}");
    }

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
            highlightEdges = null;
        }

        highlightTargets.Clear();
        highlightTargetRect = null;
    }

    /// <summary>
    /// 이름(또는 '이름/자식/경로')으로 하이라이트 대상을 찾습니다.
    /// </summary>
    private RectTransform FindHighlightTarget(string targetKey)
    {
        string[] parts = targetKey.Split('/');
        string rootName = parts[0];
        string childPath = parts.Length > 1 ? targetKey.Substring(rootName.Length + 1) : null;

        RectTransform[] rectTransforms = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < rectTransforms.Length; i++)
        {
            RectTransform rt = rectTransforms[i];
            if (rt == null || rt.name != rootName)
                continue;

            if (childPath == null)
                return rt;

            Transform child = rt.Find(childPath);
            if (child is RectTransform childRect)
                return childRect;
        }

        return null;
    }

    private void CreateHighlight()
    {
        EnsureHighlightCanvas();

        GameObject root = new GameObject("Tutorial UI Highlight", typeof(RectTransform));
        root.layer = highlightOverlayCanvas.gameObject.layer;
        highlightRect = (RectTransform)root.transform;
        highlightRect.SetParent(highlightOverlayCanvas.transform, false);
        highlightRect.anchorMin = highlightRect.anchorMax = new Vector2(0.5f, 0.5f);
        highlightRect.pivot = new Vector2(0.5f, 0.5f);

        // 아주 옅은 안쪽 빛
        highlightImage = root.AddComponent<Image>();
        highlightImage.raycastTarget = false;
        highlightImage.color = new Color(1f, 0.85f, 0.35f, 0.06f);

        // 테두리 4변
        highlightEdges = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject edge = new GameObject("Edge", typeof(RectTransform));
            edge.layer = root.layer;
            RectTransform ert = (RectTransform)edge.transform;
            ert.SetParent(highlightRect, false);
            bool horizontal = i < 2;
            ert.anchorMin = horizontal ? new Vector2(0f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 0f);
            ert.anchorMax = horizontal ? new Vector2(1f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 1f);
            ert.pivot = new Vector2(0.5f, 0.5f);
            ert.sizeDelta = horizontal ? new Vector2(HighlightThickness * 2f, HighlightThickness) : new Vector2(HighlightThickness, HighlightThickness * 2f);
            ert.anchoredPosition = Vector2.zero;
            Image img = edge.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = new Color(1f, 0.85f, 0.3f, 1f);
            highlightEdges[i] = img;
        }

        UpdateHighlightTransform();
    }

    /// <summary>
    /// 대사창(오버레이 캔버스)보다 위에 그려지는 하이라이트 전용 캔버스를 만듭니다. 입력은 막지 않습니다.
    /// </summary>
    private void EnsureHighlightCanvas()
    {
        if (highlightOverlayCanvas != null)
            return;

        GameObject go = new GameObject("[Canvas] Tutorial Highlight", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        highlightOverlayCanvas = go.AddComponent<Canvas>();
        highlightOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        highlightOverlayCanvas.overrideSorting = true;
        highlightOverlayCanvas.sortingOrder = HighlightSortingOrder;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        highlightCanvas = highlightOverlayCanvas;
    }

    private IEnumerator PulseHighlight()
    {
        while (highlightRect != null)
        {
            UpdateHighlightTransform();
            float k = (Mathf.Sin(Time.unscaledTime * 3.5f) + 1f) * 0.5f;
            if (highlightEdges != null)
            {
                foreach (Image edge in highlightEdges)
                    edge.color = new Color(1f, Mathf.Lerp(0.7f, 0.95f, k), Mathf.Lerp(0.2f, 0.55f, k), Mathf.Lerp(0.55f, 1f, k));
            }
            if (highlightImage != null)
                highlightImage.color = new Color(1f, 0.85f, 0.35f, Mathf.Lerp(0.03f, 0.1f, k));
            yield return null;
        }
    }

    /// <summary>
    /// 대상 UI가 실제로 그려지는 화면 영역(자식 그래픽 포함)을 찾아 테두리를 맞춥니다.
    /// </summary>
    private void UpdateHighlightTransform()
    {
        if (highlightRect == null || highlightOverlayCanvas == null)
            return;

        if (!TryGetTargetsScreenRect(out Rect screenRect))
        {
            highlightRect.gameObject.SetActive(false);
            return;
        }

        if (!highlightRect.gameObject.activeSelf)
            highlightRect.gameObject.SetActive(true);

        // 오버레이 캔버스(ConstantPixelSize, scaleFactor 1)는 화면 픽셀 = 로컬 단위입니다.
        float scale = highlightOverlayCanvas.scaleFactor > 0f ? highlightOverlayCanvas.scaleFactor : 1f;
        Vector2 center = (screenRect.center - new Vector2(Screen.width, Screen.height) * 0.5f) / scale;
        Vector2 size = screenRect.size / scale + Vector2.one * HighlightPadding * 2f;
        highlightRect.anchoredPosition = center;
        highlightRect.sizeDelta = size;
    }

    /// <summary>
    /// 모든 하이라이트 대상의 화면 좌표 영역을 합칩니다.
    /// 묶음 오브젝트는 자기 영역과 실제 보이는 UI가 다를 수 있으므로 활성 그래픽들의 영역을 사용합니다.
    /// </summary>
    private bool TryGetTargetsScreenRect(out Rect screenRect)
    {
        screenRect = default;
        bool found = false;
        Vector2 min = Vector2.zero, max = Vector2.zero;
        Vector3[] corners = new Vector3[4];

        foreach (RectTransform target in highlightTargets)
        {
            if (target == null || !target.gameObject.activeInHierarchy)
                continue;

            Canvas canvas = target.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;

            bool anyGraphic = false;
            foreach (Graphic graphic in target.GetComponentsInChildren<Graphic>(false))
            {
                if (graphic == null || !graphic.enabled || graphic.color.a <= 0.01f)
                    continue;
                graphic.rectTransform.GetWorldCorners(corners);
                Accumulate(corners, cam, ref found, ref min, ref max);
                anyGraphic = true;
            }

            if (!anyGraphic)
            {
                target.GetWorldCorners(corners);
                Accumulate(corners, cam, ref found, ref min, ref max);
            }
        }

        if (found)
            screenRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return found;
    }

    private static void Accumulate(Vector3[] corners, Camera cam, ref bool found, ref Vector2 min, ref Vector2 max)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            if (!found)
            {
                min = max = p;
                found = true;
            }
            else
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
        }
    }

    // ------------------------------------------------------------------ 대사창 배치

    /// <summary>
    /// 강조 대상이 화면 아래쪽(대사창 자리)에 있으면 대사창을 화면 위쪽으로 올리고,
    /// 화면 전체를 덮는 어두운 배경을 옅게 해서 강조 대상이 보이게 합니다.
    /// </summary>
    private void ApplyDialogueLayoutForHighlight()
    {
        RestoreDialogueLayout();

        if (ConversationManager.Instance == null || highlightTargets.Count == 0)
            return;
        if (!TryGetTargetsScreenRect(out Rect targetRect))
            return;

        GameObject dialogueCanvas = ConversationManager.Instance.dialogueCanvas;
        if (dialogueCanvas == null)
            return;

        Transform background = dialogueCanvas.transform.Find("[Image] Background Panel");
        if (background != null && background.TryGetComponent(out Image bg))
        {
            dimmedBackground = bg;
            savedBackgroundAlpha = bg.color.a;
            Color c = bg.color;
            c.a = Mathf.Min(c.a, 0.35f);
            bg.color = c;
        }

        Transform parent = dialogueCanvas.transform.Find("[Parent] Conversation Dialogue Parent");
        Transform box = parent != null ? parent.Find("[Image] Background Panel (1)") : null;
        if (parent is RectTransform parentRect && box is RectTransform boxRect)
        {
            // 대사 시작 전에는 대사 캔버스가 비활성이라 includeInactive 로 찾아야 합니다.
            Canvas[] canvases = dialogueCanvas.GetComponentsInParent<Canvas>(true);
            Canvas dialogueRootCanvas = canvases.Length > 0 ? canvases[canvases.Length - 1] : null;
            if (dialogueRootCanvas == null)
                return;
            float scale = dialogueRootCanvas.scaleFactor > 0f ? dialogueRootCanvas.scaleFactor : 1f;
            float boxTopOnScreen = boxRect.rect.height * scale;
            if (targetRect.yMin < boxTopOnScreen)
            {
                movedDialogueParent = parentRect;
                savedDialogueParentPosition = parentRect.anchoredPosition;
                parentRect.anchoredPosition = savedDialogueParentPosition + new Vector2(0f, Mathf.Max(0f, Screen.height / scale - boxRect.rect.height));
            }
        }
    }

    private void RestoreDialogueLayout()
    {
        if (movedDialogueParent != null)
        {
            movedDialogueParent.anchoredPosition = savedDialogueParentPosition;
            movedDialogueParent = null;
        }

        if (dimmedBackground != null)
        {
            Color c = dimmedBackground.color;
            c.a = savedBackgroundAlpha;
            dimmedBackground.color = c;
            dimmedBackground = null;
        }
    }
}
