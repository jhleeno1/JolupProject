using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BattleUIManager : Singleton<BattleUIManager>
{
    [Header("UI 설정")]
    public TMP_Text combatDebugText;
    public TMP_Text stageText;
    public Transform deckContentObject;
    public GameObject deckActionButtonPrefab;
    public Button turnStartButton;

    [Header("Deck Region Indicators")]
    public GameObject onAttackIndicator;
    public GameObject onDefenseIndicator;

    [Header("VS Info UI")]
    public Transform playerActionContent;
    public Transform enemyActionContent;
    public GameObject plannedActionPrefab;
    public Transform dividerContent;
    public GameObject dividerPrefab;

    [Header("Upper Info - Ally")]
    public Slider allyHpBar;
    public TMP_Text allyHpText;
    public Slider allyFatigueBar;
    public Slider allyPlannedFatigueBar; // 추가된 예정 피로도 바
    public TMP_Text allyFatigueText;
    public Transform allyEffectRegion;

    [Header("Upper Info - Enemy")]
    public Slider enemyHpBar;
    public TMP_Text enemyHpText;
    public Slider enemyFatigueBar;
    /// <summary>적의 현재 피로도(주황)를 표시하는 바입니다. 하얀 바(예정 행동 후 남을 피로도) 뒤에 깔려 소모 예정분을 보여 줍니다.</summary>
    public Slider enemyPlannedFatigueBar;
    public TMP_Text enemyFatigueText;
    public Transform enemyEffectRegion;

    [Header("Action Info")]
    public GameObject actionInfoPanel;
    public TMP_Text actionInfoNameText;
    public TMP_Text actionInfoDescText;
    public Image actionInfoImage;

    private Unit currentAlly;
    private Unit currentEnemy;

    // 비주얼 재생 중 OnStatusChanged를 무시하기 위한 플래그
    private bool isInVisualPlayback = false;

    private System.Func<bool> currentExecuteAction;
    private bool isInitialized;

    /// <summary>
    /// 플레이어 측 예정 행동 버튼 목록입니다.
    /// </summary>
    private readonly List<PlannedActionButton> playerPlannedActionButtons = new List<PlannedActionButton>();

    /// <summary>
    /// 적 측 예정 행동 버튼 목록입니다.
    /// </summary>
    private readonly List<PlannedActionButton> enemyPlannedActionButtons = new List<PlannedActionButton>();

    /// <summary>
    /// 플레이어 측 예정 행동 버튼을 외부 표시 컨트롤러가 조회할 때 사용하는 목록입니다.
    /// </summary>
    public IReadOnlyList<PlannedActionButton> PlayerPlannedActionButtons => playerPlannedActionButtons;

    /// <summary>
    /// 적 측 예정 행동 버튼을 외부 표시 컨트롤러가 조회할 때 사용하는 목록입니다.
    /// </summary>
    public IReadOnlyList<PlannedActionButton> EnemyPlannedActionButtons => enemyPlannedActionButtons;

    private void OnEnable()
    {
        Global.Core.InputManager.OnStartGame += OnStartGameInput;
    }

    private void OnDisable()
    {
        Global.Core.InputManager.OnStartGame -= OnStartGameInput;
    }

    private void ExecuteActionOnce()
    {
        // 이미 실행되었거나 실행할 액션이 없다면 무시합니다. (동시 입력 오류 방지)
        if (currentExecuteAction == null) return;

        var action = currentExecuteAction;
        currentExecuteAction = null; // 즉시 null로 만들어 2번째 호출부터는 차단

        if (turnStartButton != null) 
        {
            turnStartButton.interactable = false; // 버튼 상호작용도 차단
        }

        bool completed = action.Invoke();
        if (!completed)
        {
            currentExecuteAction = action;
            if (turnStartButton != null)
                turnStartButton.interactable = true;
        }
    }

    private void OnStartGameInput()
    {
        // 턴 시작 버튼이 활성화되어 있고 누를 수 있는 상태일 때만 실행
        if (turnStartButton != null && turnStartButton.gameObject.activeInHierarchy && turnStartButton.interactable)
        {
            ExecuteActionOnce();
        }
    }

    protected override void Awake()
    {
        base.Awake();
    }

    public void Initialize()
    {
        if (isInitialized)
        {
            ResetUIState();
            return;
        }

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStarted += TrackUnitsFromField;
            BattleManager.Instance.OnCombatLogUpdated += UpdateDebugText;
            BattleManager.Instance.OnPlayerActionRequest += HandlePlayerActionRequest;
            BattleManager.Instance.OnPlayerActionCompleted += HandlePlayerActionFinished;

            // BattleVisualManager 이벤트 구독
            if (BattleManager.Instance.VisualManager != null)
            {
                var vm = BattleManager.Instance.VisualManager;
                vm.OnVisualsStarted += HandleVisualsStarted;
                vm.OnVisualsEnded += HandleVisualsEnded;
                vm.OnVisualStatusUpdate += HandleVisualStatusUpdate;
            }
        }

        ResetUIState();
        isInitialized = true;
    }

    void OnDestroy()
    {
        Uninitialize();
    }

    public void Uninitialize()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStarted -= TrackUnitsFromField;
            BattleManager.Instance.OnCombatLogUpdated -= UpdateDebugText;
            BattleManager.Instance.OnPlayerActionRequest -= HandlePlayerActionRequest;
            BattleManager.Instance.OnPlayerActionCompleted -= HandlePlayerActionFinished;

            if (BattleManager.Instance.VisualManager != null)
            {
                var vm = BattleManager.Instance.VisualManager;
                vm.OnVisualsStarted -= HandleVisualsStarted;
                vm.OnVisualsEnded -= HandleVisualsEnded;
                vm.OnVisualStatusUpdate -= HandleVisualStatusUpdate;
            }
        }

        ClearTrackedUnits();
        isInitialized = false;
    }

    public void ResetUIState()
    {
        isInVisualPlayback = false;
        if (FlowBarUI.Instance != null)
            FlowBarUI.Instance.Hide();
        currentExecuteAction = null;
        ClearTrackedUnits();
        ClearDeckUI();
        HideExecuteButton();
    }

    private void ClearTrackedUnits()
    {
        if (currentAlly != null) currentAlly.OnStatusChanged -= HandleAllyStatusChanged;
        if (currentEnemy != null) currentEnemy.OnStatusChanged -= HandleEnemyStatusChanged;

        currentAlly = null;
        currentEnemy = null;
    }

    private void TrackUnitsFromField()
    {
        if (BattleManager.Instance == null) return;
        
        Unit ally = BattleManager.Instance.field.allies.Count > 0 ? BattleManager.Instance.field.allies[0] : null;
        Unit enemy = BattleManager.Instance.field.enemies.Count > 0 ? BattleManager.Instance.field.enemies[0] : null;

        TrackUnits(ally, enemy);
    }

    private void TrackUnits(Unit ally, Unit enemy)
    {
        if (currentAlly != ally)
        {
            if (currentAlly != null) currentAlly.OnStatusChanged -= HandleAllyStatusChanged;
            currentAlly = ally;
            if (currentAlly != null) 
            {
                currentAlly.OnStatusChanged += HandleAllyStatusChanged;
                UpdateAllyUI();
            }
        }

        if (currentEnemy != enemy)
        {
            if (currentEnemy != null) currentEnemy.OnStatusChanged -= HandleEnemyStatusChanged;
            currentEnemy = enemy;
            if (currentEnemy != null)
            {
                currentEnemy.OnStatusChanged += HandleEnemyStatusChanged;
                UpdateEnemyUI();
            }
        }
    }

    // ── 비주얼 모드 핸들러 ──

    private void HandleVisualsStarted()
    {
        isInVisualPlayback = true;
    }

    private void HandleVisualsEnded()
    {
        isInVisualPlayback = false;
        // 실제 Unit 값으로 강제 동기화
        UpdateAllyUI();
        UpdateEnemyUI();
    }

    private void HandleVisualStatusUpdate(VisualEvent evt)
    {

        // 스냅샷 데이터로 해당 유닛의 UI를 갱신
        if (currentAlly != null && (evt.sourceUnit == currentAlly || evt.targetUnit == currentAlly))
        {
            bool isSource = evt.sourceUnit == currentAlly;
            int hp = isSource ? evt.sourceHp : evt.targetHp;
            int fatigue = isSource ? evt.sourceFatigue : evt.targetFatigue;
            int flow = isSource ? evt.sourceFlow : evt.targetFlow;
            int shield = isSource ? evt.sourceShield : evt.targetShield;
            UpdateAllyUIFromSnapshot(hp, fatigue, flow, shield);
        }

        if (currentEnemy != null && (evt.sourceUnit == currentEnemy || evt.targetUnit == currentEnemy))
        {
            bool isSource = evt.sourceUnit == currentEnemy;
            int hp = isSource ? evt.sourceHp : evt.targetHp;
            int fatigue = isSource ? evt.sourceFatigue : evt.targetFatigue;
            int flow = isSource ? evt.sourceFlow : evt.targetFlow;
            int shield = isSource ? evt.sourceShield : evt.targetShield;
            UpdateEnemyUIFromSnapshot(hp, fatigue, flow, shield);
        }
    }

    /// <summary>
    /// OnStatusChanged 핸들러: 비주얼 재생 중이면 무시합니다.
    /// </summary>
    private void HandleAllyStatusChanged()
    {
        if (isInVisualPlayback) return;
        UpdateAllyUI();
    }

    private void HandleEnemyStatusChanged()
    {
        if (isInVisualPlayback) return;
        UpdateEnemyUI();
    }

    private void UpdateAllyUI()
    {
        if (currentAlly == null) return;
        if (allyHpBar != null)
        {
            allyHpBar.maxValue = currentAlly.maxHp;
            allyHpBar.value = currentAlly.currentHp;
        }
        if (allyHpText != null)
        {
            allyHpText.text = $"<size=150%>{currentAlly.currentHp}</size>/{currentAlly.maxHp}";
        }

        if (allyPlannedFatigueBar != null)
        {
            allyPlannedFatigueBar.maxValue = currentAlly.maxFatigue;
            allyPlannedFatigueBar.value = currentAlly.currentFatigue;
        }
        if (allyFatigueBar != null)
        {
            allyFatigueBar.maxValue = currentAlly.maxFatigue;
            int remainingFatigue = Mathf.Max(0, currentAlly.currentFatigue - currentAlly.plannedFatigueCost);
            allyFatigueBar.value = remainingFatigue;
            // Debug.Log($"[UI 피로도 연산] 전체 피로도: {currentAlly.maxFatigue} | 현재 피로도 (주황색 바 value): {currentAlly.currentFatigue} | 소모 예정 코스트: {currentAlly.plannedFatigueCost} | 실제 남을 피로도 (하얀색 바 value): {remainingFatigue}");
        }
        if (allyFatigueText != null)
        {
            allyFatigueText.text = $"<size=150%>{currentAlly.currentFatigue}</size>/{currentAlly.maxFatigue}";
        }
    }

    private void UpdateEnemyUI()
    {
        if (currentEnemy == null) return;
        if (enemyHpBar != null)
        {
            enemyHpBar.maxValue = currentEnemy.maxHp;
            enemyHpBar.value = currentEnemy.currentHp;
        }
        if (enemyHpText != null)
        {
            enemyHpText.text = $"<size=150%>{currentEnemy.currentHp}</size>/{currentEnemy.maxHp}";
        }

        if (enemyPlannedFatigueBar != null)
        {
            enemyPlannedFatigueBar.maxValue = currentEnemy.maxFatigue;
            enemyPlannedFatigueBar.value = currentEnemy.currentFatigue;
        }
        if (enemyFatigueBar != null)
        {
            enemyFatigueBar.maxValue = currentEnemy.maxFatigue;
            enemyFatigueBar.value = Mathf.Max(0, currentEnemy.currentFatigue - currentEnemy.plannedFatigueCost);
        }
        if (enemyFatigueText != null)
        {
            enemyFatigueText.text = $"<size=150%>{currentEnemy.currentFatigue}</size>/{currentEnemy.maxFatigue}";
        }
    }

    // ── 스냅샷 기반 UI 갱신 (비주얼 재생 중) ──

    private void UpdateAllyUIFromSnapshot(int hp, int fatigue, int flow, int shield)
    {
        if (currentAlly == null) return;
        if (allyHpBar != null)
        {
            allyHpBar.maxValue = currentAlly.maxHp;
            allyHpBar.value = hp;
        }
        if (allyHpText != null)
        {
            allyHpText.text = $"<size=150%>{hp}</size>/{currentAlly.maxHp}";
        }

        if (allyPlannedFatigueBar != null)
        {
            allyPlannedFatigueBar.maxValue = currentAlly.maxFatigue;
            allyPlannedFatigueBar.value = fatigue;
        }
        if (allyFatigueBar != null)
        {
            allyFatigueBar.maxValue = currentAlly.maxFatigue;
            allyFatigueBar.value = fatigue; // 비주얼 중에는 스냅샷 피로도 값 그대로 표시
        }
        if (allyFatigueText != null)
        {
            allyFatigueText.text = $"<size=150%>{fatigue}</size>/{currentAlly.maxFatigue}";
        }
    }

    private void UpdateEnemyUIFromSnapshot(int hp, int fatigue, int flow, int shield)
    {
        if (currentEnemy == null) return;
        if (enemyHpBar != null)
        {
            enemyHpBar.maxValue = currentEnemy.maxHp;
            enemyHpBar.value = hp;
        }
        if (enemyHpText != null)
        {
            enemyHpText.text = $"<size=150%>{hp}</size>/{currentEnemy.maxHp}";
        }

        if (enemyPlannedFatigueBar != null)
        {
            enemyPlannedFatigueBar.maxValue = currentEnemy.maxFatigue;
            enemyPlannedFatigueBar.value = fatigue;
        }
        if (enemyFatigueBar != null)
        {
            enemyFatigueBar.maxValue = currentEnemy.maxFatigue;
            enemyFatigueBar.value = fatigue; // 비주얼 중에는 스냅샷 피로도 값 그대로 표시
        }
        if (enemyFatigueText != null)
        {
            enemyFatigueText.text = $"<size=150%>{fatigue}</size>/{currentEnemy.maxFatigue}";
        }
    }

    public void UpdateDebugText(string message)
    {
        if (combatDebugText != null)
            combatDebugText.text = message;
    }

    public void UpdateStageText(int stage)
    {
        if (stageText != null)
            stageText.text = $"Stage {stage}";
    }

    public void UpdateStageText(int stage, string nodeLabel)
    {
        if (stageText == null)
            return;

        if (string.IsNullOrWhiteSpace(nodeLabel))
            stageText.text = $"Stage {stage}";
        else
            stageText.text = $"Stage {stage} - {nodeLabel}";
    }

    public void UpdateStageText(StageNodeRuntimeData nodeData)
    {
        if (stageText == null || nodeData == null)
            return;

        UpdateStageText(nodeData.StageNumber, nodeData.DisplayName);
    }

    public void GenerateDeckUI(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        if (deckContentObject == null || deckActionButtonPrefab == null) return;
        ClearDeckUI();

        if (onAttackIndicator != null) onAttackIndicator.SetActive(isAttackTurn);
        if (onDefenseIndicator != null) onDefenseIndicator.SetActive(!isAttackTurn);

        // 공격 턴이면 공격 행동 목록을, 수비 턴이면 수비 행동 목록을 가져옵니다.
        List<DeckAction> actionsToShow = isAttackTurn ? playerUnit.attackActions : playerUnit.defenseActions;

        // 덱 UI 생성 직후 고정 액션 설명창에 표시할 첫 번째 덱 버튼입니다.
        DeckActionButton firstDeckButton = null;

        foreach (DeckAction action in actionsToShow)
        {
            GameObject btnObj = Instantiate(deckActionButtonPrefab, deckContentObject);
            DeckActionButton deckBtn = btnObj.GetComponent<DeckActionButton>();
            if (deckBtn != null)
            {
                deckBtn.Setup(action, playerUnit);
                if (firstDeckButton == null)
                    firstDeckButton = deckBtn;
                deckBtn.OnActionSelected += (a) => UpdatePlannedActionsUI(playerUnit, enemyUnit, isAttackTurn);
            }
        }

        if (firstDeckButton != null)
            firstDeckButton.ShowFixedActionInfo();

        UpdatePlannedActionsUI(playerUnit, enemyUnit, isAttackTurn);
    }

    #region Planned Action UI

    /// <summary>
    /// 현재 턴의 예정 행동 UI를 갱신하고 행동 대응선 수량을 예정 행동 대응 수에 맞춥니다.
    /// </summary>
    public void UpdatePlannedActionsUI(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        ClearPlannedActionButtons();

        // 화면 최상단 흐름 바: 이번 턴 공격자의 흐름과 스케줄 마우스 오버 예상치를 표시합니다.
        Transform statRoot = allyHpBar != null && allyHpBar.transform.parent != null && allyHpBar.transform.parent.parent != null
            ? allyHpBar.transform.parent.parent
            : transform;
        FlowBarUI flowBar = FlowBarUI.Ensure(statRoot);
        if (flowBar != null)
            flowBar.SetContext(playerUnit, enemyUnit, isAttackTurn);

        List<ActionInstance> playerPlanned = isAttackTurn ? playerUnit.plannedAttackActions : playerUnit.plannedDefenseActions;
        List<ActionInstance> enemyPlanned = isAttackTurn ? enemyUnit.plannedDefenseActions : enemyUnit.plannedAttackActions;

        if (playerActionContent != null && plannedActionPrefab != null)
        {
            foreach (var a in playerPlanned)
            {
                GameObject obj = Instantiate(plannedActionPrefab, playerActionContent);
                PlannedActionButton btn = obj.GetComponent<PlannedActionButton>();
                if (btn != null)
                {
                    btn.Setup(a, playerUnit, true, () => UpdatePlannedActionsUI(playerUnit, enemyUnit, isAttackTurn));
                    playerPlannedActionButtons.Add(btn);
                }
            }
        }

        if (enemyActionContent != null && plannedActionPrefab != null)
        {
            foreach (var a in enemyPlanned)
            {
                GameObject obj = Instantiate(plannedActionPrefab, enemyActionContent);
                PlannedActionButton btn = obj.GetComponent<PlannedActionButton>();
                if (btn != null)
                {
                    btn.Setup(a, enemyUnit, false, null);
                    enemyPlannedActionButtons.Add(btn);
                }
            }
        }

        if (dividerContent != null && dividerPrefab != null)
        {
            // 내 유닛과 적 유닛의 예정 행동이 서로 대응되는 수만큼 Divider를 생성합니다.
            int dividerCount = Mathf.Min(playerPlanned.Count, enemyPlanned.Count);
            SyncDividerUI(dividerCount);
        }
    }

    public void ClearDeckUI()
    {
        ClearDeckSelectionUI();
        ClearVSInfoUI();
        HideActionInfo();
    }

    /// <summary>
    /// 덱 선택 영역과 턴 진행 표시를 정리합니다.
    /// </summary>
    public void ClearDeckSelectionUI()
    {
        if (deckContentObject != null)
        {
            foreach (Transform child in deckContentObject) Destroy(child.gameObject);
        }

        if (onAttackIndicator != null) onAttackIndicator.SetActive(false);
        if (onDefenseIndicator != null) onDefenseIndicator.SetActive(false);
    }

    /// <summary>
    /// 예정 행동과 행동 대응선 UI를 정리합니다.
    /// </summary>
    public void ClearVSInfoUI()
    {
        ClearPlannedActionButtons();
        ClearDividers();
    }

    /// <summary>
    /// 현재 표시 중인 예정 행동 버튼 전체에 비주얼 표시 상태를 적용합니다.
    /// </summary>
    /// <param name="visualState">적용할 비주얼 표시 상태입니다.</param>
    public void SetAllPlannedActionButtonVisualState(PlannedActionButton.VisualState visualState)
    {
        foreach (PlannedActionButton button in playerPlannedActionButtons)
        {
            if (button != null)
                button.SetVisualState(visualState);
        }

        foreach (PlannedActionButton button in enemyPlannedActionButtons)
        {
            if (button != null)
                button.SetVisualState(visualState);
        }
    }

    /// <summary>
    /// 예정 행동 버튼 영역만 정리하여 버튼 갱신 흐름을 분리합니다.
    /// </summary>
    private void ClearPlannedActionButtons()
    {
        playerPlannedActionButtons.Clear();
        enemyPlannedActionButtons.Clear();

        if (playerActionContent != null)
            foreach (Transform child in playerActionContent) Destroy(child.gameObject);
        if (enemyActionContent != null)
            foreach (Transform child in enemyActionContent) Destroy(child.gameObject);
    }

    /// <summary>
    /// 행동 대응선 수량을 현재 예정 행동 대응 수와 맞춥니다.
    /// </summary>
    private void SyncDividerUI(int dividerCount)
    {
        if (dividerContent == null || dividerPrefab == null)
            return;

        while (dividerContent.childCount < dividerCount)
        {
            SpawnDivider();
        }

        while (dividerContent.childCount > dividerCount)
        {
            ReturnDivider(dividerContent.GetChild(dividerContent.childCount - 1).gameObject);
        }
    }

    /// <summary>
    /// 모든 행동 대응선을 풀로 반환하여 예정 행동 UI 종료 상태를 만듭니다.
    /// </summary>
    private void ClearDividers()
    {
        if (dividerContent != null)
        {
            for (int i = dividerContent.childCount - 1; i >= 0; i--)
            {
                ReturnDivider(dividerContent.GetChild(i).gameObject);
            }
        }
    }

    /// <summary>
    /// 행동 대응선 프리팹을 풀에서 가져와 예정 행동 UI에 배치합니다.
    /// </summary>
    private GameObject SpawnDivider()
    {
        GameObject dividerObj;
        if (PoolManager.Instance != null)
            dividerObj = PoolManager.Instance.Spawn(dividerPrefab, Vector3.zero, dividerContent, 0f);
        else
            dividerObj = Instantiate(dividerPrefab, dividerContent);

        NormalizeDividerTransform(dividerObj);
        return dividerObj;
    }

    /// <summary>
    /// 사용이 끝난 행동 대응선을 풀로 반환하거나 씬에서 정리합니다.
    /// </summary>
    private void ReturnDivider(GameObject dividerObj)
    {
        if (dividerObj == null)
            return;

        if (PoolManager.Instance != null && dividerPrefab != null)
            PoolManager.Instance.ReturnToPool(dividerObj, dividerPrefab.name);
        else
            Destroy(dividerObj);
    }

    /// <summary>
    /// 풀에서 재사용된 행동 대응선의 UI 계층과 RectTransform 값을 현재 컨텐츠 기준으로 정렬합니다.
    /// </summary>
    private void NormalizeDividerTransform(GameObject dividerObj)
    {
        if (dividerObj == null)
            return;

        Transform dividerTransform = dividerObj.transform;
        dividerTransform.SetParent(dividerContent, false);
        dividerTransform.SetAsLastSibling();

        if (dividerTransform is RectTransform rectTransform)
        {
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
        }
        else
        {
            dividerTransform.localPosition = Vector3.zero;
            dividerTransform.localRotation = Quaternion.identity;
            dividerTransform.localScale = Vector3.one;
        }
    }

    #endregion

    /// <summary>
    /// Shows the execute button with an action that completes on click.
    /// </summary>
    public void ShowExecuteButton(UnityEngine.Events.UnityAction onClickAction)
    {
        ShowExecuteButton(() =>
        {
            onClickAction?.Invoke();
            return true;
        });
    }

    /// <summary>
    /// Shows the execute button with an action that reports successful completion.
    /// </summary>
    public void ShowExecuteButton(System.Func<bool> onClickAction)
    {
        if (turnStartButton != null)
        {
            currentExecuteAction = onClickAction;

            turnStartButton.gameObject.SetActive(true);
            turnStartButton.interactable = true; // 다시 누를 수 있도록 복구
            turnStartButton.onClick.RemoveAllListeners();
            turnStartButton.onClick.AddListener(ExecuteActionOnce);
        }
    }

    public void HideExecuteButton()
    {
        if (turnStartButton != null)
        {
            turnStartButton.gameObject.SetActive(false);
            currentExecuteAction = null; // 초기화
        }
    }

    private void HandlePlayerActionRequest(Unit playerUnit, Unit enemyUnit, bool isAttackTurn)
    {
        // 행동 선택 단계에서는 연출이 끝나 있어야 합니다. 연출이 중간에 끊겨 종료 신호를 못 받았더라도
        // 여기서 재생 모드를 풀고 실제 값으로 다시 그려, 상태 바가 예전 값에 멈춰 있지 않게 합니다.
        isInVisualPlayback = false;
        TrackUnits(playerUnit, enemyUnit);
        UpdateAllyUI();
        UpdateEnemyUI();
        GenerateDeckUI(playerUnit, enemyUnit, isAttackTurn);
        ShowExecuteButton(new System.Func<bool>(() => BattleManager.Instance.ConfirmPlayerAction()));
    }

    private void HandlePlayerActionFinished()
    {
        ClearDeckSelectionUI();
        SetAllPlannedActionButtonVisualState(PlannedActionButton.VisualState.Waiting);
        HideExecuteButton();
    }

    public void ShowActionInfo(string name, string desc, Sprite icon)
    {
        // 씬 연결 누락 상황에서도 고정 설명창 이미지를 프리팹 자식 구조에서 회수합니다.
        if (actionInfoImage == null)
            actionInfoImage = FindActionInfoImage();

        if (actionInfoNameText != null) actionInfoNameText.text = name;
        if (actionInfoDescText != null) actionInfoDescText.text = desc;

        if (actionInfoImage != null)
        {
            if (icon != null)
            {
                actionInfoImage.sprite = icon;
                actionInfoImage.gameObject.SetActive(true);
            }
            else
            {
                actionInfoImage.gameObject.SetActive(false);
            }
        }

        if (actionInfoPanel != null) actionInfoPanel.SetActive(true);
        else 
        {
            // 패널이 없다면 텍스트라도 개별적으로 켭니다.
            if (actionInfoNameText != null) actionInfoNameText.gameObject.SetActive(true);
            if (actionInfoDescText != null) actionInfoDescText.gameObject.SetActive(true);
        }
    }

    public void HideActionInfo()
    {
        if (actionInfoPanel != null) actionInfoPanel.SetActive(false);
        else 
        {
            if (actionInfoNameText != null) actionInfoNameText.gameObject.SetActive(false);
            if (actionInfoDescText != null) actionInfoDescText.gameObject.SetActive(false);
            if (actionInfoImage != null) actionInfoImage.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 고정 액션 설명창 아래에 배치된 액션 이미지 컴포넌트를 이름 기준으로 찾습니다.
    /// </summary>
    /// <returns>고정 설명창에서 사용할 액션 이미지 컴포넌트입니다.</returns>
    private Image FindActionInfoImage()
    {
        if (actionInfoPanel == null)
            return null;

        foreach (Transform child in actionInfoPanel.GetComponentsInChildren<Transform>(true))
        {
            if ((child.name == "[Image] Action Image" || child.name == "[Image] ActionImage") &&
                child.TryGetComponent(out Image image))
            {
                return image;
            }
        }

        return null;
    }
}
