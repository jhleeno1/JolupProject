# Stage Route Provider + DAG Progression Design

## 1. 결론

현재 필요한 설계는 단순히 `StageRouteManager`를 DAG 전용 구조로 바꾸는 것이 아니다.

핵심은 **스테이지 진행 규칙을 메인 코드에서 분리하고, DAG는 그 진행 규칙의 한 구현체로 두는 것**이다.

즉, 앞으로의 방향은 다음과 같다.

```text
StageRouteManager
-> IStageRouteProvider
   -> LinearStageRouteProvider
   -> DagStageRouteProvider
   -> TutorialRouteProvider
   -> BossRushRouteProvider
   -> PracticeBattleRouteProvider
```

이 구조에서 `StageRouteManager`는 현재 어떤 컨텐츠가 실행 중인지에 따라 알맞은 `IStageRouteProvider`를 사용한다. 메인 진행 코드는 더 이상 `튜토리얼이면`, `보스 러시면`, `DAG 맵이면` 같은 예외를 직접 알 필요가 없다.

## 2. 문제 정의

기존 구조는 `currentStage + 1` 방식의 선형 진행에 가깝다.

```text
Stage 1
-> Stage 2
-> Stage 3
-> Stage 4
-> Boss
```

이 방식은 단순한 스테이지 진행에는 적합하지만, 컨텐츠 종류가 늘어나면 문제가 생긴다.

예를 들어 다음 컨텐츠들이 추가된다고 가정한다.

- 튜토리얼
- 연습 전투
- 보스 러시
- 로그라이크식 DAG 맵
- 이벤트 전투
- 고정 보상방
- 챕터별 특수 루트

이때 진행 규칙이 메인 코드에 박혀 있으면 다음과 같은 코드가 생기기 쉽다.

```csharp
if (isTutorial)
{
    // 튜토리얼 전용 진행
}
else if (isBossRush)
{
    // 보스 러시 전용 진행
}
else if (isPracticeBattle)
{
    // 연습 전투 전용 종료 처리
}
else if (isDagMap)
{
    // DAG 선택 진행
}
else
{
    MoveToNextStage();
}
```

이 구조는 처음에는 빠르게 보이지만, 장기적으로는 다음 문제가 생긴다.

1. 컨텐츠가 추가될 때마다 메인 진행 코드가 수정된다.
2. 단발성 컨텐츠가 늘수록 예외 분기가 누적된다.
3. 진행 버그가 생기면 어떤 컨텐츠 예외가 원인인지 추적하기 어렵다.
4. DAG를 메인 구조로 고정해도, DAG에 맞지 않는 컨텐츠가 다시 예외가 된다.
5. 저장/로드, 보상, UI 복귀 흐름이 컨텐츠별로 엉키기 쉽다.

따라서 문제의 본질은 **DAG가 필요한가**가 아니라, **진행 규칙의 의존성을 어떻게 끊을 것인가**다.

## 3. 설계 목표

이 설계의 목표는 다음과 같다.

1. `StageRouteManager`가 특정 진행 방식에 종속되지 않게 한다.
2. 선형 진행, DAG 진행, 튜토리얼, 보스 러시, 연습 전투를 같은 인터페이스로 다룬다.
3. 컨텐츠 추가 시 메인 진행 코드 수정 없이 Provider 추가로 대응한다.
4. `StageManager`는 노드 실행에만 집중하고, 다음 경로 결정은 하지 않는다.
5. 맵 UI는 선택 가능한 노드를 표시하고 선택 입력만 전달한다.
6. 세이브/로드는 현재 실행 중인 Provider의 상태를 저장하고 복원한다.
7. 기존 `StageNodeDefinition`, `StageNodeRuntimeData`, 보상/전투 실행 구조는 최대한 재사용한다.

## 4. 핵심 설계 원칙

### 4.1 DAG를 고정 구조로 만들지 않는다

DAG는 로그라이크식 맵에는 적합하다.

```text
Start
-> A, B, C
-> D, E
-> Boss
```

하지만 모든 컨텐츠가 DAG일 필요는 없다.

튜토리얼은 고정 순서가 필요할 수 있다.

```text
Intro
-> Move Tutorial
-> Card Tutorial
-> Practice Battle
-> Reward Tutorial
```

보스 러시는 선택 없이 연속 전투일 수 있다.

```text
Boss 1
-> Boss 2
-> Boss 3
-> Clear
```

연습 전투는 단일 노드 실행 후 바로 종료될 수 있다.

```text
Practice Battle
-> Return To Lobby
```

따라서 DAG를 메인 진행 구조로 고정하면, DAG가 아닌 컨텐츠가 다시 예외가 된다.

정답은 `StageRouteManager`가 DAG를 직접 아는 것이 아니라, `IStageRouteProvider`가 진행 규칙을 담당하도록 분리하는 것이다.

### 4.2 메인 코드는 진행 규칙을 모른다

메인 진행 코드는 다음 질문만 한다.

```text
현재 노드는 무엇인가?
선택 가능한 다음 노드는 무엇인가?
이 노드를 선택할 수 있는가?
현재 노드가 완료됐는가?
런이 끝났는가?
저장할 상태는 무엇인가?
```

이 질문에 대한 답은 현재 Provider가 제공한다.

### 4.3 StageManager는 실행만 담당한다

`StageManager`는 전투, 상점, 이벤트, 보상 같은 노드를 실행한다.

하지만 다음 노드가 무엇인지는 결정하지 않는다.

기존 방식:

```csharp
CompleteCurrentNode();
StageRouteManager.Instance.MoveToNextNode();
```

목표 방식:

```csharp
CompleteCurrentNode();
StageRouteManager.Instance.NotifyNodeCompleted(currentNodeUid);
```

이후 다음 선택지를 보여줄지, 자동으로 다음 노드를 실행할지, 런을 종료할지는 Provider가 결정한다.

## 5. 전체 아키텍처

```text
[LobbyUIController]
  - 런 타입 선택
  - StageRunConfiguration 선택
  - GameStateManager.StartNewRun(config)

        |
        v

[GameStateManager]
  - 새 런 시작
  - 런 종료
  - 로비/전투/맵 상태 전환

        |
        v

[StageRouteManager]
  - 현재 IStageRouteProvider 보유
  - CurrentNode 제공
  - SelectNode 전달
  - NotifyNodeCompleted 전달
  - Save/Load 중계

        |
        v

[IStageRouteProvider]
  - 구체적인 진행 규칙 담당
  - 선형, DAG, 튜토리얼, 보스 러시, 연습 전투 구현체로 분리

        |
        v

[StageManager]
  - CurrentNode 실행
  - 전투/상점/이벤트/보상 처리
  - 완료 후 StageRouteManager에 알림

        |
        v

[StageMapUI / NodeSelectionUI]
  - 선택 가능한 노드 표시
  - 잠긴 노드 표시
  - 노드 클릭 시 StageRouteManager.SelectNode(nodeUid)
```

## 6. 주요 컴포넌트

### 6.1 StageRouteManager

`StageRouteManager`는 진행 시스템의 Facade 역할을 한다.

외부 시스템은 `StageRouteManager`만 호출하고, 내부의 Provider 구현체를 직접 알지 않는다.

책임:

- 현재 Provider 보관
- 런 시작 시 Provider 초기화
- 현재 노드 조회
- 선택 가능한 다음 노드 조회
- 노드 선택 요청 전달
- 노드 완료 알림 전달
- 런 완료 여부 확인
- 저장/로드 중계
- 진행 상태 변경 이벤트 발행

예상 API:

```csharp
public class StageRouteManager : MonoBehaviour
{
    private IStageRouteProvider routeProvider;

    public StageNodeRuntimeData CurrentNode => routeProvider.GetCurrentNode();
    public bool IsRunCompleted => routeProvider.IsRunCompleted;

    public void InitializeNewRun(StageRunConfiguration config)
    {
        routeProvider = StageRouteProviderFactory.Create(config);
        routeProvider.Initialize(new StageRunContext(config));
        OnRouteChanged?.Invoke();
    }

    public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes()
    {
        return routeProvider.GetSelectableNextNodes();
    }

    public void SelectNode(string nodeUid)
    {
        routeProvider.SelectNode(nodeUid);
        OnCurrentNodeChanged?.Invoke(routeProvider.GetCurrentNode());
    }

    public void NotifyNodeCompleted(string nodeUid)
    {
        routeProvider.NotifyNodeCompleted(nodeUid);

        if (routeProvider.IsRunCompleted)
        {
            OnRunCompleted?.Invoke();
            return;
        }

        OnRouteChanged?.Invoke();
    }
}
```

`StageRouteManager`가 하지 말아야 할 일:

- `currentStage + 1` 계산
- DAG 간선 직접 계산
- 튜토리얼 순서 직접 분기
- 보스 러시 진행 직접 분기
- 컨텐츠 타입별 예외 처리

### 6.2 IStageRouteProvider

진행 규칙을 표현하는 핵심 인터페이스다.

```csharp
public interface IStageRouteProvider
{
    void Initialize(StageRunContext context);

    StageNodeRuntimeData GetCurrentNode();
    IReadOnlyList<StageNodeRuntimeData> GetAllNodes();
    IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes();

    bool CanSelectNode(string nodeUid);
    void SelectNode(string nodeUid);
    void NotifyNodeCompleted(string nodeUid);

    bool IsRunCompleted { get; }

    StageRouteSaveData CaptureSaveData();
    void Restore(StageRunContext context, StageRouteSaveData saveData);
}
```

각 구현체는 이 인터페이스만 만족하면 된다.

### 6.3 StageRouteProviderFactory

런 설정에 따라 Provider를 생성한다.

```csharp
public static class StageRouteProviderFactory
{
    public static IStageRouteProvider Create(StageRunConfiguration config)
    {
        switch (config.routeMode)
        {
            case StageRouteMode.Linear:
                return new LinearStageRouteProvider();

            case StageRouteMode.Dag:
                return new DagStageRouteProvider();

            case StageRouteMode.Tutorial:
                return new TutorialRouteProvider();

            case StageRouteMode.BossRush:
                return new BossRushRouteProvider();

            case StageRouteMode.PracticeBattle:
                return new PracticeBattleRouteProvider();

            default:
                throw new ArgumentOutOfRangeException(nameof(config.routeMode));
        }
    }
}
```

### 6.4 StageRunConfiguration

런의 전체 설정을 담는다.

```csharp
public enum StageRouteMode
{
    Linear,
    Dag,
    Tutorial,
    BossRush,
    PracticeBattle
}

public class StageRunConfiguration : ScriptableObject
{
    public string runId;
    public StageRouteMode routeMode;

    public StageNodeDefinition startNode;
    public StageNodeDefinition bossNode;
    public StageNodeGenerationTable middleNodeTable;

    public int finalDepth;
    public Vector2Int nodesPerDepthRange;
    public int maxOutgoingBranches;
    public int maxIncomingBranches;
    public bool allowPathMerge;

    public List<StageNodeDefinition> fixedNodes;
}
```

모든 필드가 모든 Provider에서 사용될 필요는 없다.

예를 들어:

- `DagStageRouteProvider`: `finalDepth`, `nodesPerDepthRange`, `middleNodeTable` 사용
- `LinearStageRouteProvider`: `fixedNodes` 또는 기존 스테이지 리스트 사용
- `TutorialRouteProvider`: `fixedNodes` 사용
- `BossRushRouteProvider`: 보스 노드 리스트 사용
- `PracticeBattleRouteProvider`: 단일 전투 노드 사용

### 6.5 StageRunContext

Provider 초기화에 필요한 런타임 의존성을 담는다.

```csharp
public class StageRunContext
{
    public StageRunConfiguration Config { get; }
    public int Seed { get; }
    public IStageNodeDefinitionResolver DefinitionResolver { get; }

    public StageRunContext(
        StageRunConfiguration config,
        int seed,
        IStageNodeDefinitionResolver definitionResolver)
    {
        Config = config;
        Seed = seed;
        DefinitionResolver = definitionResolver;
    }
}
```

`StageNodeDefinition`은 저장 데이터에 직접 넣기 어렵기 때문에, 로드 시 `nodeId`로 다시 찾는 Resolver가 필요하다.

## 7. Runtime Data Model

### 7.1 StageNodeRuntimeData

```csharp
[Serializable]
public class StageNodeRuntimeData
{
    public string nodeUid;
    public string nodeId;

    public int depth;
    public int lane;

    public StageNodeType nodeType;
    public string displayName;
    public bool isCompleted;

    public List<string> parentNodeIds = new List<string>();
    public List<string> childNodeIds = new List<string>();

    public List<string> tags = new List<string>();

    [NonSerialized]
    private StageNodeDefinition definition;

    public StageNodeDefinition Definition => definition;

    public void BindDefinition(StageNodeDefinition resolvedDefinition)
    {
        definition = resolvedDefinition;
    }
}
```

필드 의미:

- `nodeUid`: 런 안에서 노드를 식별하는 고유 ID
- `nodeId`: 원본 `StageNodeDefinition` 식별자
- `depth`: 난이도, 보상, 맵 세로 위치 기준
- `lane`: DAG 맵 UI의 가로 위치 기준
- `parentNodeIds`: DAG에서 이전 노드 목록
- `childNodeIds`: DAG에서 다음 노드 목록
- `tags`: 튜토리얼, 엘리트, 강제 이벤트 같은 확장 메타데이터
- `definition`: 런타임에서 다시 바인딩되는 ScriptableObject 참조

중요한 점은 `parentNodeIds`, `childNodeIds`가 DAG 전용 필드처럼 보이지만, 다른 Provider에서도 필요하면 쓸 수 있고 필요 없으면 비워둘 수 있다는 것이다.

### 7.2 StageRouteSaveData

```csharp
[Serializable]
public class StageRouteSaveData
{
    public StageRouteMode routeMode;
    public string runId;
    public int seed;

    public string currentNodeUid;
    public List<StageNodeRuntimeData> generatedNodes = new List<StageNodeRuntimeData>();

    public Dictionary<string, string> providerState = new Dictionary<string, string>();
}
```

저장해야 하는 정보:

- 어떤 Provider였는가
- 어떤 런 설정이었는가
- 어떤 seed로 생성됐는가
- 현재 노드는 무엇인가
- 생성된 노드 목록은 무엇인가
- 각 노드의 완료 상태는 무엇인가
- Provider 전용 상태는 무엇인가

`providerState`는 최소한으로만 사용한다. 대부분의 상태는 `generatedNodes`, `currentNodeUid`, `isCompleted`로 표현하는 것이 좋다.

## 8. Provider별 설계

### 8.1 LinearStageRouteProvider

기존 선형 진행을 감싸는 Provider다.

흐름:

```text
Node 1
-> Node 2
-> Node 3
-> Boss
```

동작:

- 초기화 시 고정 노드 리스트 생성
- 각 노드의 `childNodeIds`는 다음 노드 하나
- `GetSelectableNextNodes()`는 현재 노드 완료 후 다음 노드 하나 반환
- 선택 UI 없이 자동 선택해도 된다
- 기존 구조 호환용 첫 마일스톤으로 적합하다

이 Provider를 먼저 만들면 기존 동작을 유지하면서 `StageRouteManager`의 의존성만 분리할 수 있다.

### 8.2 DagStageRouteProvider

로그라이크식 선택 맵을 담당한다.

흐름 예시:

```text
Start
  -> A, B, C

A -> D, E
B -> E, F
C -> F

D, E, F -> Boss
```

책임:

- seed 기반 DAG 생성
- depth/lane 배치 생성
- parent/child 간선 생성
- 도달 가능성 검증
- 선택 가능한 다음 노드 계산
- 보스 도달 및 런 완료 처리

생성 절차:

```text
1. Start 노드 생성
2. 중간 depth별 노드 생성
3. Boss 노드 생성
4. 인접 depth 사이 간선 연결
5. 모든 노드가 Start에서 도달 가능한지 검증
6. 모든 노드가 Boss로 이어질 수 있는지 검증
7. currentNodeUid를 Start로 설정
```

선택 가능 조건:

```text
현재 노드가 완료됨
AND 후보 노드가 currentNode.childNodeIds에 포함됨
AND 후보 노드가 아직 완료되지 않음
```

주의할 점:

- 플레이어가 노드 선택 후 전투에 들어간다.
- 전투 승리 직후 바로 다음 노드로 이동하지 않는다.
- 보상 선택까지 끝난 뒤 `NotifyNodeCompleted()`를 호출한다.
- 그 후 맵 UI로 돌아와 다음 선택지를 보여준다.

### 8.3 TutorialRouteProvider

튜토리얼은 보통 DAG보다 고정 순서와 조건부 안내가 중요하다.

흐름 예시:

```text
Intro
-> MoveTutorial
-> CardTutorial
-> PracticeBattle
-> RewardTutorial
-> End
```

특징:

- 대부분 자동 진행
- 특정 UI 조작 완료 전까지 다음 노드 잠금 가능
- 튜토리얼 전용 조건은 Provider 내부 상태로 관리
- 메인 `StageRouteManager`에는 튜토리얼 분기가 들어가지 않는다

### 8.4 BossRushRouteProvider

보스 러시는 선택형 맵 없이 연속 전투를 실행할 수 있다.

흐름 예시:

```text
Boss 1
-> Reward
-> Boss 2
-> Reward
-> Boss 3
-> Clear
```

특징:

- 선택 가능한 다음 노드는 보통 하나
- 보상 노드를 중간에 자동 삽입할 수 있음
- 난이도 스케일링은 boss index 또는 depth로 처리
- 완료 조건은 마지막 보스 클리어

### 8.5 PracticeBattleRouteProvider

연습 전투는 가장 단순한 Provider다.

흐름:

```text
PracticeBattle
-> Complete
```

특징:

- 노드 하나만 생성
- 완료 후 바로 런 종료
- 세이브 대상에서 제외해도 됨
- 테스트용 Provider로도 유용함

## 9. 실행 흐름

### 9.1 새 런 시작

```text
1. 로비에서 컨텐츠 선택
2. StageRunConfiguration 선택
3. GameStateManager.StartNewRun(config)
4. StageRouteManager.InitializeNewRun(config)
5. StageRouteProviderFactory.Create(config)
6. Provider.Initialize(context)
7. StageRouteManager.OnRouteChanged 발생
8. UI가 현재 노드 또는 선택 가능 노드 표시
```

### 9.2 노드 선택

```text
1. StageMapUI가 GetSelectableNextNodes()로 버튼 표시
2. 플레이어가 노드 클릭
3. StageRouteManager.SelectNode(nodeUid)
4. Provider.CanSelectNode(nodeUid) 검증
5. Provider가 currentNodeUid 변경
6. StageManager.ExecuteNode(CurrentNode)
```

### 9.3 전투 노드 완료

```text
1. StageManager가 전투 실행
2. 전투 승리
3. Reward UI 표시
4. 보상 선택 완료
5. StageManager.CompleteCurrentNode()
6. StageRouteManager.NotifyNodeCompleted(currentNodeUid)
7. Provider가 노드 완료 처리
8. 런 완료가 아니면 StageMapUI로 복귀
9. 다음 선택 가능 노드 표시
```

### 9.4 상점/이벤트/휴식 노드 완료

```text
1. 노드 선택
2. 해당 UI 또는 효과 실행
3. 처리 완료
4. StageRouteManager.NotifyNodeCompleted(currentNodeUid)
5. 다음 선택 상태로 전환
```

### 9.5 런 완료

```text
1. 마지막 노드 완료
2. Provider.IsRunCompleted == true
3. StageRouteManager.OnRunCompleted 발생
4. GameStateManager.EndRun(result)
5. 결과 UI 또는 로비로 이동
```

## 10. UI 설계

### 10.1 StageMapUI

`StageMapUI`는 DAG 전용처럼 시작해도 되지만, 가능하면 Provider 기반으로 설계한다.

책임:

- 전체 노드 표시
- 노드 상태 표시
- 선택 가능한 노드만 클릭 가능 처리
- 노드 클릭 이벤트 전달
- DAG일 경우 연결선 표시

노드 상태:

```text
Completed
Current
Selectable
Locked
Boss
Hidden
```

상태 계산은 UI가 직접 추론하지 않는 편이 좋다.

가능하면 `StageRouteManager` 또는 Provider가 다음 정보를 제공한다.

```csharp
public enum StageNodeViewState
{
    Completed,
    Current,
    Selectable,
    Locked,
    Hidden
}
```

```csharp
public StageNodeViewState GetNodeViewState(string nodeUid);
```

### 10.2 DAG UI 배치

DAG 노드는 `depth`, `lane`을 기준으로 배치한다.

```text
x = lane
y = depth
```

연결선은 `parentNodeIds`, `childNodeIds`를 기준으로 그린다.

초기 구현에서는 완성형 UI보다 다음이 먼저다.

```text
1. 선택 가능한 노드 버튼 표시
2. 클릭하면 해당 노드 실행
3. 완료 후 다음 선택지 갱신
4. 보스까지 도달 가능
```

연결선, 애니메이션, 노드 아이콘, 경로 하이라이트는 그 다음 마일스톤에서 붙인다.

## 11. Save/Load 설계

### 11.1 저장

저장 시 `StageRouteManager`는 현재 Provider에게 상태를 요청한다.

```csharp
public StageRouteSaveData CaptureSaveData()
{
    return routeProvider.CaptureSaveData();
}
```

Provider는 다음을 저장한다.

```text
routeMode
runId
seed
currentNodeUid
generatedNodes
completed states
provider-specific state
```

### 11.2 로드

로드 절차:

```text
1. StageRouteSaveData 로드
2. routeMode와 runId로 StageRunConfiguration 복원
3. StageRouteProviderFactory.Create(config)
4. Provider.Restore(context, saveData)
5. generatedNodes 복원
6. nodeUid Dictionary 재구성
7. nodeId로 StageNodeDefinition 재바인딩
8. currentNodeUid 복원
9. StageRouteManager.OnRouteChanged 발생
10. UI 갱신
```

주의:

`StageNodeDefinition` 같은 ScriptableObject 참조는 직접 저장하지 않는다. 저장에는 `nodeId`만 넣고, 로드 후 Resolver가 다시 연결한다.

## 12. 이벤트 설계

`StageRouteManager`는 다음 이벤트를 제공한다.

```csharp
public event Action OnRouteChanged;
public event Action<StageNodeRuntimeData> OnCurrentNodeChanged;
public event Action<StageNodeRuntimeData> OnNodeCompleted;
public event Action OnRunCompleted;
```

이벤트 사용:

- `StageMapUI`: `OnRouteChanged`를 받아 맵 갱신
- `StageManager`: `OnCurrentNodeChanged`를 받아 노드 실행
- `GameStateManager`: `OnRunCompleted`를 받아 런 종료
- Save 시스템: 필요 시 진행 변경 시점에 저장

## 13. 구현 순서

### Step 1. 인터페이스 추가

추가:

- `IStageRouteProvider`
- `StageRouteMode`
- `StageRunContext`
- `StageRouteSaveData`

목표:

- 아직 동작 변경 없이 진행 규칙을 분리할 준비를 한다.

### Step 2. 기존 선형 진행을 Provider로 이동

추가:

- `LinearStageRouteProvider`

변경:

- 기존 `currentStage + 1` 로직을 `LinearStageRouteProvider` 내부로 옮긴다.
- `StageRouteManager`는 Provider를 호출하게 바꾼다.

검증:

- 기존 선형 스테이지 진행이 동일하게 동작해야 한다.

### Step 3. StageManager의 자동 이동 제거

변경:

- `StageManager.CompleteCurrentNode()`에서 다음 노드를 직접 결정하지 않는다.
- `StageRouteManager.NotifyNodeCompleted(currentNodeUid)`만 호출한다.

검증:

- 선형 Provider에서는 기존처럼 다음 노드로 진행되어야 한다.
- StageManager에는 컨텐츠별 진행 예외가 없어야 한다.

### Step 4. DAG Provider 추가

추가:

- `DagStageRouteProvider`
- DAG 생성기
- DAG 검증 로직

구현:

- Start 생성
- 중간 depth별 노드 생성
- Boss 생성
- 간선 연결
- 도달 가능성 검증
- 선택 가능한 다음 노드 계산

검증:

- 모든 노드가 Start에서 도달 가능
- 모든 중간 노드가 Boss로 연결
- 완료 후 다음 선택지가 갱신
- Boss 완료 시 런 종료

### Step 5. 임시 선택 UI 추가

초기에는 완성형 맵 UI가 아니어도 된다.

목표:

- `GetSelectableNextNodes()` 결과를 버튼으로 표시
- 클릭 시 `SelectNode(nodeUid)`
- 노드 실행 후 다시 선택지 표시

이 단계가 안정화된 뒤 연결선이 있는 DAG 맵 UI를 만든다.

### Step 6. Save/Load 연결

구현:

- Provider별 `CaptureSaveData()`
- Provider별 `Restore()`
- `StageNodeDefinition` 재바인딩

검증:

- DAG 중간에서 저장 후 로드
- 완료된 노드 상태 유지
- 현재 노드 유지
- 선택 가능한 다음 노드 유지

### Step 7. 특수 컨텐츠 Provider 추가

추가 우선순위:

1. `PracticeBattleRouteProvider`
2. `BossRushRouteProvider`
3. `TutorialRouteProvider`

이 순서가 좋은 이유:

- 연습 전투는 가장 단순해서 인터페이스 검증에 좋다.
- 보스 러시는 선형이지만 보상 삽입 등 변형이 있다.
- 튜토리얼은 조건부 진행이 많아 마지막에 붙이는 편이 안전하다.

## 14. 테스트 계획

### 14.1 Unit Test

Provider 단위 테스트:

```text
LinearStageRouteProvider
- 첫 노드가 올바른가
- 완료 후 다음 노드가 선택되는가
- 마지막 노드 완료 시 IsRunCompleted가 true인가

DagStageRouteProvider
- seed가 같으면 같은 맵이 생성되는가
- 모든 노드가 Start에서 도달 가능한가
- 모든 노드가 Boss로 이어지는가
- 완료된 노드의 child만 선택 가능한가
- 잠긴 노드는 선택할 수 없는가

PracticeBattleRouteProvider
- 단일 노드 완료 후 즉시 런 완료인가
```

### 14.2 Integration Test

흐름 테스트:

```text
새 런 시작
-> 노드 선택
-> StageManager 실행
-> 노드 완료
-> 다음 선택지 갱신
-> 최종 노드 완료
-> 런 종료
```

### 14.3 Save/Load Test

```text
DAG 런 시작
-> 노드 2개 완료
-> 저장
-> 로드
-> 완료 상태 유지 확인
-> 현재 노드 유지 확인
-> 다음 선택 가능 노드 유지 확인
```

## 15. 리스크와 대응

### 리스크 1. 추상화가 너무 커질 수 있음

대응:

- 처음부터 모든 Provider를 만들지 않는다.
- `LinearStageRouteProvider`와 `DagStageRouteProvider`만 먼저 만든다.
- 나머지는 인터페이스가 실제로 충분한지 검증한 뒤 추가한다.

### 리스크 2. UI가 Provider별로 달라질 수 있음

대응:

- UI는 `GetAllNodes()`, `GetSelectableNextNodes()`, `GetNodeViewState()`만 사용한다.
- DAG 연결선이 없는 Provider는 노드를 리스트 형태로 표시해도 된다.

### 리스크 3. SaveData가 Provider마다 달라질 수 있음

대응:

- 공통 상태는 `StageRouteSaveData`에 둔다.
- Provider 전용 상태는 최소화한다.
- 가능하면 노드 목록과 현재 노드만으로 복원 가능하게 만든다.

### 리스크 4. 기존 코드와 한 번에 충돌할 수 있음

대응:

- 기존 선형 진행을 먼저 Provider로 감싼다.
- 동작을 바꾸기 전에 의존성만 분리한다.
- DAG는 그 다음 단계에서 추가한다.

## 16. 최종 권장안

최종 권장안은 다음이다.

```text
DAG로 가는 것은 맞다.
하지만 DAG를 StageRouteManager의 고정 구조로 만들면 안 된다.
StageRouteManager는 IStageRouteProvider에 의존해야 한다.
DAG는 DagStageRouteProvider라는 구현체로 둔다.
튜토리얼, 보스 러시, 연습 전투도 각각 Provider로 분리한다.
```

이 구조의 장점:

- 컨텐츠 추가 시 메인 진행 코드 수정이 줄어든다.
- 단발성 컨텐츠도 예외가 아니라 독립 Provider가 된다.
- DAG 맵은 주력 컨텐츠로 확장 가능하다.
- 기존 선형 진행도 유지 가능하다.
- 저장/로드와 UI 갱신 흐름이 명확해진다.
- 진행 버그가 생겼을 때 Provider 단위로 원인을 좁힐 수 있다.

## 17. 첫 번째 마일스톤

처음 목표는 완성형 DAG 맵 UI가 아니다.

첫 번째 마일스톤은 다음이다.

```text
1. IStageRouteProvider 추가
2. 기존 선형 진행을 LinearStageRouteProvider로 이동
3. StageRouteManager가 Provider만 호출하도록 변경
4. StageManager에서 다음 노드 직접 이동 제거
5. DagStageRouteProvider 데이터 생성 구현
6. 임시 UI로 선택 가능한 노드 표시
7. 전투 완료 후 다음 선택지로 복귀
8. Boss 완료 시 런 클리어
```

이 마일스톤이 끝나면 이후 컨텐츠는 다음 방식으로 추가하면 된다.

```text
새 컨텐츠 필요
-> 새 StageRunConfiguration 작성
-> 필요하면 새 IStageRouteProvider 구현
-> StageRouteProviderFactory에 등록
-> 메인 진행 코드는 수정하지 않음
```

이것이 현재 대화에서 정리된 설계의 핵심이다.
