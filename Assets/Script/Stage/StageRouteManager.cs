using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 현재 런의 라우트 제공자를 초기화하고 노드 진입 흐름을 중계하는 매니저입니다.
/// </summary>
public class StageRouteManager : Singleton<StageRouteManager>
{
    /// <summary>
    /// 런에서 첫 노드가 사용하는 기본 스테이지 번호입니다.
    /// </summary>
    public const int StartStageNumber = 1;

    /// <summary>
    /// 현재 실행 중인 노드의 스테이지 번호입니다.
    /// </summary>
    [Header("Route Progress")]
    [Min(StartStageNumber)] public int currentStage = StartStageNumber;

    /// <summary>
    /// 현재 런에 사용할 최상위 설정 에셋입니다.
    /// </summary>
    [Header("Stage Run Config")]
    [SerializeField] private StageRunConfiguration stageRunConfiguration;

    /// <summary>
    /// 새 런 생성 시 무작위 시드를 사용할지 여부입니다.
    /// </summary>
    [SerializeField] private bool useRandomSeed = true;

    /// <summary>
    /// 고정 시드 모드에서 사용할 시드 값입니다.
    /// </summary>
    [SerializeField] private int fixedSeed = 12345;

    /// <summary>
    /// 현재 라우트 제공자가 생성한 런타임 노드 목록입니다.
    /// </summary>
    private readonly List<StageNodeRuntimeData> generatedStageNodes = new List<StageNodeRuntimeData>();

    /// <summary>
    /// 현재 런 생성에 사용된 시드 값입니다.
    /// </summary>
    private int generatedSeed;

    /// <summary>
    /// 현재 런의 라우트 진행 규칙을 제공하는 객체입니다.
    /// </summary>
    private IStageRouteProvider routeProvider;

    /// <summary>
    /// 현재 라우트 제공자가 생성한 런타임 노드 목록을 반환합니다.
    /// </summary>
    public IReadOnlyList<StageNodeRuntimeData> GeneratedStageNodes => generatedStageNodes;

    /// <summary>
    /// 현재 런 생성에 사용된 시드 값을 반환합니다.
    /// </summary>
    public int GeneratedSeed => generatedSeed;

    /// <summary>
    /// 현재 런에 연결된 최상위 설정 에셋을 반환합니다.
    /// </summary>
    public StageRunConfiguration CurrentRunConfiguration => stageRunConfiguration;

    /// <summary>
    /// 라우트가 생성되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action<IReadOnlyList<StageNodeRuntimeData>> OnStageRouteGenerated;

    /// <summary>
    /// 라우트 표시 상태가 변경되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action OnRouteChanged;

    /// <summary>
    /// 현재 실행 대상 노드가 변경되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action<StageNodeRuntimeData> OnCurrentNodeChanged;

    /// <summary>
    /// 노드 완료가 라우트에 반영되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action<StageNodeRuntimeData> OnNodeCompleted;

    /// <summary>
    /// 현재 런이 완료되었을 때 호출되는 이벤트입니다.
    /// </summary>
    public event System.Action OnRunCleared;

    /// <summary>
    /// 싱글톤 기반 초기화를 수행합니다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>
    /// 로비에서 선택한 런 설정을 현재 라우트 매니저에 지정합니다.
    /// </summary>
    public void SetRunConfiguration(StageRunConfiguration config)
    {
        stageRunConfiguration = config;
        Debug.Log($"[StageRouteManager] Run configuration set to: {(config != null ? config.name : "null")}");
    }

    /// <summary>
    /// 새 런 상태를 초기화하고 첫 노드에 진입합니다.
    /// </summary>
    public void InitializeNewRun()
    {
        Debug.Log("[StageRouteManager] 새 게임: 맵 뼈대를 처음부터 생성합니다.");
        currentStage = StartStageNumber;
        ResetRunState();
        BuildStageRun();
        EnterCurrentStageNode();
    }

    /// <summary>
    /// 현재 경로 제공자의 진행 상태를 저장 데이터로 캡처합니다.
    /// </summary>
    public StageRouteSaveData CaptureRouteSaveData()
    {
        return routeProvider != null ? routeProvider.CaptureSaveData() : new StageRouteSaveData();
    }

    /// <summary>
    /// 저장된 경로 상태를 현재 실행 문맥으로 복구하고 현재 노드에 진입합니다.
    /// </summary>
    public void RestoreRouteFromSaveData(StageRouteSaveData saveData)
    {
        if (saveData == null || saveData.generatedNodes == null || saveData.generatedNodes.Count == 0)
        {
            InitializeNewRun();
            return;
        }

        Debug.Log($"[StageRouteManager] 세이브 파일 로드: {saveData.routeMode} 루트 복구중...");

        generatedStageNodes.Clear();
        generatedSeed = saveData.seed;
        fixedSeed = saveData.seed;

        routeProvider = StageRouteProviderFactory.Create(saveData.routeMode);
        routeProvider.Restore(new StageRunContext(stageRunConfiguration, generatedSeed), saveData);
        SyncGeneratedNodesFromProvider();

        StageNodeRuntimeData currentNode = routeProvider.GetCurrentNode();
        currentStage = currentNode != null ? currentNode.StageNumber : StartStageNumber;

        OnStageRouteGenerated?.Invoke(generatedStageNodes);
        OnRouteChanged?.Invoke();
        EnterCurrentStageNode();
    }

    /// <summary>
    /// 새 런에 포함되는 보조 진행 상태를 초기화합니다.
    /// </summary>
    private void ResetRunState()
    {
        if (RunEconomyManager.Instance != null)
            RunEconomyManager.Instance.ResetRun();

        if (RunShopStateRepository.Instance != null)
            RunShopStateRepository.Instance.ResetRun();
    }

    /// <summary>
    /// 현재 런 설정에 맞는 라우트 제공자를 생성하고 라우트 노드를 준비합니다.
    /// </summary>
    private void BuildStageRun()
    {
        generatedStageNodes.Clear();
        generatedSeed = useRandomSeed ? System.Environment.TickCount : fixedSeed;

        Random.State previousState = Random.state;
        Random.InitState(generatedSeed);

        routeProvider = StageRouteProviderFactory.Create(stageRunConfiguration);
        routeProvider.Initialize(new StageRunContext(stageRunConfiguration, generatedSeed));
        SyncGeneratedNodesFromProvider();

        Random.state = previousState;
        OnStageRouteGenerated?.Invoke(generatedStageNodes);
        OnRouteChanged?.Invoke();
    }

    /// <summary>
    /// 현재 라우트 제공자가 가리키는 노드에 진입합니다.
    /// </summary>
    private void EnterCurrentStageNode()
    {
        StageNodeRuntimeData nodeData = routeProvider != null ? routeProvider.GetCurrentNode() : null;
        if (nodeData == null)
        {
            Debug.LogWarning($"[StageRouteManager] Stage node for stage {currentStage} was not found.");
            return;
        }

        currentStage = nodeData.StageNumber;

        // 맵 UI 및 진행 텍스트 등의 업데이트는 루트를 관리하는 이 매니저에서 호출하거나 이관됨
        if (MapManager.Instance != null)
            MapManager.Instance.UpdateMap(nodeData);

        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.UpdateStageText(nodeData);

        OnCurrentNodeChanged?.Invoke(nodeData);

        // 실제 해당 노드의 실행(Execution)은 분리된 StageManager에게 넘김
        if (StageManager.Instance != null)
        {
            StageManager.Instance.ExecuteNode(nodeData);
        }
        else
        {
            Debug.LogWarning("[StageRouteManager] StageManager 인스턴스가 존재하지 않아 노드를 실행할 수 없습니다!");
        }
    }

    /// <summary>
    /// 짧은 지연 뒤 현재 노드 완료 처리를 요청합니다.
    /// </summary>
    public void MoveToNextNode()
    {
        StartCoroutine(NextStageRoutine());
    }

    /// <summary>
    /// 현재 경로 제공자가 알려주는 실행 대상 노드입니다.
    /// </summary>
    public StageNodeRuntimeData CurrentNode => routeProvider != null ? routeProvider.GetCurrentNode() : null;

    /// <summary>
    /// 현재 경로 제공자가 런 완료 상태인지 알려줍니다.
    /// </summary>
    public bool IsRunCompleted => routeProvider != null && routeProvider.IsRunCompleted;

    /// <summary>
    /// 현재 경로 제공자가 구현한 확장 기능을 요청합니다.
    /// </summary>
    public T GetRouteFeature<T>() where T : class
    {
        return routeProvider as T;
    }

    /// <summary>
    /// 경로 제공자가 계산한 진행 결과를 메인 진행 흐름에 반영합니다.
    /// </summary>
    public void ApplyRouteProgress(StageRouteProgressResult progressResult)
    {
        SyncGeneratedNodesFromProvider();

        if (progressResult.CompletedNode != null)
            OnNodeCompleted?.Invoke(progressResult.CompletedNode);

        switch (progressResult.State)
        {
            case StageRouteProgressState.EnterCurrentNode:
                OnRouteChanged?.Invoke();
                EnterCurrentStageNode();
                break;
            case StageRouteProgressState.AwaitingRouteInput:
                OnRouteChanged?.Invoke();
                break;
            case StageRouteProgressState.RunCompleted:
                Debug.Log("[StageRouteManager] All stages cleared. Route End!");
                OnRunCleared?.Invoke();
                break;
            case StageRouteProgressState.None:
            default:
                OnRouteChanged?.Invoke();
                break;
        }
    }

    /// <summary>
    /// 현재 노드 완료 사실을 경로 제공자에 전달하고 계산된 진행 결과를 적용합니다.
    /// </summary>
    public void NotifyNodeCompleted(string nodeUid)
    {
        if (routeProvider == null)
            return;

        ApplyRouteProgress(routeProvider.CompleteCurrentNode(nodeUid));
    }

    /// <summary>
    /// 지연 뒤 현재 노드 완료 처리를 요청하는 코루틴입니다.
    /// </summary>
    private IEnumerator NextStageRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        StageNodeRuntimeData currentNode = routeProvider != null ? routeProvider.GetCurrentNode() : null;
        if (currentNode != null)
            NotifyNodeCompleted(currentNode.NodeUid);
    }

    /// <summary>
    /// 라우트 제공자의 노드 목록을 매니저의 읽기 전용 목록에 동기화합니다.
    /// </summary>
    private void SyncGeneratedNodesFromProvider()
    {
        generatedStageNodes.Clear();
        if (routeProvider != null)
            generatedStageNodes.AddRange(routeProvider.GetAllNodes());
    }
}
