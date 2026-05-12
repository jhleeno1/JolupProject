# Stage Route DAG Map Design Report

## 1. Purpose

현재 스테이지 진행 구조는 `StageRouteManager`가 `currentStage + 1` 방식으로 다음 노드를 실행하는 선형 구조다. 이 방식은 구현이 단순하지만, 플레이어가 다음 목적지를 선택하는 로그라이크식 맵 구조를 만들기 어렵다.

목표는 다음 흐름을 지원하는 것이다.

```text
로비
-> 게임 시작
-> 런 맵 생성
-> 생성된 맵 노드 표시
-> 플레이어가 노드 선택
-> 전투/상점/이벤트/보상 노드 실행
-> 보상 처리
-> 다음 선택 가능한 노드 표시
-> 다음 노드 선택
-> 최종 보스
```

이 구조를 위해 스테이지 루트를 단순 리스트가 아니라, 분기와 합류가 가능한 레이어 기반 DAG(Directed Acyclic Graph) 구조로 설계한다.

## 2. Current Structure And Limitations

현재 구조의 중심은 `StageRouteManager`다.

- `generatedStageNodes`는 `List<StageNodeRuntimeData>`로 생성된다.
- 현재 위치는 `currentStage` 숫자 하나로 표현된다.
- 다음 진행은 `MoveToNextNode()`에서 `currentStage + 1`로 처리된다.
- 현재 노드는 `FindNode(stageNumber)`로 찾는다.
- 세이브 데이터도 `currentStageNumber` 중심으로 저장된다.

이 구조는 다음과 같은 한계가 있다.

1. 플레이어 선택이 들어갈 자리가 없다.
   - 노드 완료 후 자동으로 다음 번호의 노드가 실행된다.
   - 전투 후 “다음 노드 선택 화면”으로 돌아가는 흐름을 넣기 어렵다.

2. 같은 층에 여러 노드를 둘 수 없다.
   - `stageNumber` 하나가 하나의 노드를 의미한다.
   - `2층에 전투/상점/이벤트 중 하나 선택` 같은 구조를 표현하기 어렵다.

3. 분기 후 합류가 어렵다.
   - 로그라이크 맵은 여러 선택지가 다시 하나의 보스나 주요 지점으로 합쳐지는 구조가 자연스럽다.
   - 선형 리스트는 이런 간선을 표현할 수 없다.

4. 세이브/로드가 트리형 진행을 복원할 수 없다.
   - 현재는 `몇 번째 스테이지인가`만 저장한다.
   - 트리/DAG 구조에서는 `생성된 맵 중 어떤 노드에 있는가`, `어떤 노드들이 완료됐는가`, `어떤 다음 노드들이 선택 가능한가`를 저장해야 한다.

## 3. Why Use A Layered DAG

순수 트리 구조도 분기를 표현할 수 있지만, 이 프로젝트에는 레이어 기반 DAG가 더 적합하다.

```text
Start
  -> A, B

A -> C, D
B -> D, E

C -> F
D -> F, G
E -> G

F, G -> Boss
```

이 구조는 다음 장점이 있다.

1. 로그라이크 맵과 잘 맞는다.
   - 플레이어는 매 층에서 선택지를 갖는다.
   - 각 선택은 다음 선택지에 영향을 준다.
   - 최종적으로 보스나 핵심 이벤트로 자연스럽게 합류할 수 있다.

2. 난이도와 보상 계산이 쉽다.
   - `depth`를 기존 `stageNumber`처럼 사용할 수 있다.
   - 보상 테이블, 적 스케일링, 상점 가격, 엘리트 등장 조건 등을 `depth` 기준으로 유지할 수 있다.

3. UI 배치가 안정적이다.
   - `depth`는 세로 위치, `lane`은 가로 위치로 사용할 수 있다.
   - 맵 노드와 연결선을 그리기 쉽다.

4. 선형 구조에서 점진적으로 이전할 수 있다.
   - 기존 `StageNodeDefinition`과 노드 실행 방식은 유지할 수 있다.
   - 변경 범위는 주로 `StageRouteManager`, `StageNodeRuntimeData`, 세이브 데이터, 맵 선택 UI에 집중된다.

5. 보스 합류 구조를 만들기 쉽다.
   - 여러 경로가 하나의 보스 노드로 연결될 수 있다.
   - 챕터 중간 고정 이벤트나 휴식 지점도 합류 노드로 배치할 수 있다.

## 4. Target Runtime Data Model

`StageNodeRuntimeData`는 더 이상 단순히 `stageNumber`만 가진 노드가 아니어야 한다. 런 안에서 고유한 노드 ID와 부모/자식 연결 정보를 가져야 한다.

```csharp
[Serializable]
public class StageNodeRuntimeData
{
    public string nodeUid;
    public int depth;
    public int lane;

    public string nodeId;
    public string displayName;
    public StageNodeType nodeType;
    public bool isCompleted;

    public List<string> parentNodeIds = new List<string>();
    public List<string> childNodeIds = new List<string>();

    [NonSerialized] private StageNodeDefinition definition;
}
```

각 필드의 역할은 다음과 같다.

- `nodeUid`: 런 안에서 현재 노드를 식별하는 고유 ID다. 예: `node_3_1`.
- `depth`: 몇 번째 층인지 나타낸다. 기존 `stageNumber` 기반 로직을 대체하거나 보완한다.
- `lane`: 같은 층 안에서의 가로 위치다. 맵 UI 배치에 사용한다.
- `parentNodeIds`: 이 노드로 들어올 수 있는 이전 노드 목록이다.
- `childNodeIds`: 이 노드 완료 후 선택 가능한 다음 노드 목록이다.
- `definition`: 기존 노드 실행 로직과 연결되는 `StageNodeDefinition` 참조다.

기존 `StageNumber`가 완전히 사라질 필요는 없다. 하위 호환이나 기존 보상 계산을 위해 일시적으로 유지할 수 있지만, 장기적으로는 `depth` 중심으로 옮기는 편이 명확하다.

## 5. Target Manager Responsibilities

### 5.1 LobbyUIController

로비는 런 설정을 선택하고 새 런을 시작하는 역할만 가진다.

```text
LobbyUIController
-> StageRouteManager.SetRunConfiguration(config)
-> GameStateManager.StartNewRun()
-> StageRouteManager.InitializeNewRun()
```

로비는 생성된 맵의 세부 구조를 몰라도 된다.

### 5.2 StageRouteManager

`StageRouteManager`는 맵 생성과 진행 위치를 담당한다.

주요 책임:

- 런 시작 시 DAG 맵 생성
- `currentNodeId` 관리
- 노드 ID로 현재 노드 찾기
- 선택 가능한 다음 노드 목록 제공
- 플레이어가 선택한 노드를 현재 노드로 설정
- 노드 완료 후 다음 선택 상태로 전환
- 모든 경로가 끝났을 때 런 클리어 이벤트 발생

필요한 API 예시는 다음과 같다.

```csharp
public IReadOnlyList<StageNodeRuntimeData> GeneratedStageNodes => generatedStageNodes;
public StageNodeRuntimeData CurrentNode { get; }

public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes();
public void SelectNode(string nodeUid);
public void NotifyNodeCompleted(string nodeUid);
```

기존 `MoveToNextNode()`는 선형 구조 전용 API이므로 제거하거나 내부적으로 선택형 진행 흐름에 맞게 대체해야 한다.

### 5.3 StageManager

`StageManager`는 노드 실행에 집중한다.

주요 책임:

- 현재 선택된 노드 실행
- 전투/상점/보상/이벤트 노드 처리
- 노드 완료 시 `StageRouteManager`에 완료 알림

중요한 변경점은 `CompleteCurrentNode()`다. 현재는 노드 완료 후 바로 다음 노드로 이동한다.

```csharp
StageRouteManager.Instance.MoveToNextNode();
```

DAG 구조에서는 이 자동 이동을 제거하고 다음처럼 바꾼다.

```csharp
StageRouteManager.Instance.NotifyNodeCompleted(currentNodeData.NodeUid);
```

즉, `StageManager`는 “다음 노드가 무엇인지”를 결정하지 않는다. 다음 선택지는 `StageRouteManager`와 맵 UI가 담당한다.

### 5.4 StageMapUI Or MapManager

현재 `MapManager`는 활성 맵 오브젝트를 바꾸고 노드 진입 이벤트를 보내는 정도의 역할을 한다. DAG 맵을 표시하려면 별도의 `StageMapUI`를 두는 편이 좋다.

주요 책임:

- `StageRouteManager.OnStageRouteGenerated` 이벤트를 받아 전체 노드 렌더링
- `depth`, `lane` 기준으로 노드 버튼 배치
- `parentNodeIds`, `childNodeIds` 기준으로 연결선 표시
- 선택 가능한 노드만 클릭 가능하게 표시
- 노드 클릭 시 `StageRouteManager.SelectNode(nodeUid)` 호출

이렇게 분리하면 `MapManager`는 월드/배경 맵 관리에 남기고, 선택형 노드 맵은 `StageMapUI`가 담당하게 된다.

## 6. Target Game Flow

### 6.1 New Run Flow

```text
1. 로비에서 챕터/런 선택
2. StageRunConfiguration 선택
3. StageRouteManager.InitializeNewRun()
4. BuildStageRun()으로 DAG 맵 생성
5. StageMapUI가 생성된 맵 표시
6. Start 노드 또는 선택 가능한 첫 노드 표시
7. 플레이어가 노드 선택
8. StageRouteManager.SelectNode(nodeUid)
9. StageManager.ExecuteNode(nodeData)
```

Start 노드는 자동 실행해도 되고, 첫 번째 선택 지점으로 바로 넘어가도 된다. 현재 구조와의 호환성을 고려하면 Start 노드를 자동 실행한 뒤 첫 선택지를 보여주는 방식이 자연스럽다.

### 6.2 Battle Node Flow

```text
1. 플레이어가 전투 노드 선택
2. StageRouteManager.SelectNode(nodeUid)
3. StageManager.ExecuteNode(nodeData)
4. 전투 시작
5. 전투 승리
6. 전투 보상 UI 표시
7. 보상 선택 완료
8. StageManager.CompleteCurrentNode()
9. StageRouteManager.NotifyNodeCompleted(nodeUid)
10. StageMapUI가 다음 선택 가능한 노드 표시
```

전투 승리 직후 바로 다음 노드로 이동하지 않는 것이 핵심이다. 전투 후에는 보상까지 처리하고, 그 다음 맵 선택 화면으로 돌아와야 한다.

### 6.3 Non-Battle Node Flow

상점, 휴식, 이벤트, 보상 노드도 같은 규칙을 따른다.

```text
1. 노드 선택
2. 노드 실행
3. 해당 노드 UI 또는 효과 처리
4. 처리 완료
5. StageRouteManager.NotifyNodeCompleted(nodeUid)
6. 다음 선택 가능한 노드 표시
```

노드 종류는 다르지만, 완료 후 다음 선택지를 보여주는 흐름은 공통으로 유지한다.

## 7. Map Generation Approach

런 시작 시 `BuildStageRun()`은 다음 순서로 맵을 만든다.

1. 시작 노드 생성
2. 중간 depth별 노드 생성
3. 최종 보스 노드 생성
4. 인접 depth 사이에 간선 연결
5. 모든 노드가 시작에서 도달 가능한지 검증
6. 모든 중간 노드가 보스로 이어질 수 있는지 검증

예시 설정:

```csharp
public int finalDepth = 9;
public Vector2Int nodesPerDepthRange = new Vector2Int(2, 4);
public int maxOutgoingBranches = 2;
public int maxIncomingBranches = 2;
public bool allowPathMerge = true;
```

노드 수 예시:

```text
Depth 1: Start 1개
Depth 2: 2~3개
Depth 3: 2~4개
Depth 4: 2~4개
Depth 5: 2~3개
Depth 6: 2~4개
Depth 7: 2~3개
Depth 8: 2~3개
Depth 9: Boss 1개
```

노드 종류는 기존 `StageNodeGenerationTable`을 재사용할 수 있다. 기존에는 `stageNumber`를 기준으로 노드 타입을 뽑았지만, DAG 구조에서는 `depth`를 전달하면 된다.

```csharp
StageNodeDefinition definition =
    stageRunConfiguration.middleNodeTable.GetRandomNodeForStage(depth);
```

이렇게 하면 보상/상점/엘리트 등장 조건을 기존 방식과 비슷하게 유지할 수 있다.

## 8. Save And Load Design

세이브 구조는 `currentStageNumber` 중심에서 `currentNodeId` 중심으로 바뀌어야 한다.

```csharp
[Serializable]
public class StageSaveData
{
    public string currentNodeId;
    public int generatedSeed;
    public List<StageNodeRuntimeData> generatedNodes = new List<StageNodeRuntimeData>();
}
```

저장해야 하는 정보:

- 현재 노드 ID
- 생성 seed
- 생성된 전체 노드 목록
- 각 노드의 완료 여부
- 각 노드의 부모/자식 연결 정보
- 필요하다면 현재 선택 가능 노드 목록

로드 시에는 다음 순서가 필요하다.

```text
1. 저장된 generatedNodes 복원
2. nodeUid 기준 Dictionary 재구성
3. 각 노드의 StageNodeDefinition 재바인딩
4. currentNodeId 복원
5. StageMapUI에 맵 표시 요청
6. 현재 노드 또는 다음 선택 가능 노드 상태 복원
```

주의할 점은 `StageNodeDefinition`이 `NonSerialized` 참조라는 점이다. 저장된 `nodeId` 또는 definition asset ID를 이용해 로드 후 다시 바인딩하는 과정이 필요하다.

## 9. Implementation Plan

### Step 1. Runtime Data 확장

`StageNodeRuntimeData`에 다음 필드를 추가한다.

- `nodeUid`
- `depth`
- `lane`
- `parentNodeIds`
- `childNodeIds`

기존 `StageNumber`는 당장 제거하지 않고 `depth`와 같은 값으로 유지할 수 있다. 이렇게 하면 기존 보상, 상점, 전투 로그, UI 텍스트가 한 번에 깨지는 것을 줄일 수 있다.

### Step 2. StageRouteManager 진행 방식 변경

`currentStage` 중심 구조를 `currentNodeId` 중심 구조로 바꾼다.

추가할 주요 멤버:

```csharp
private readonly Dictionary<string, StageNodeRuntimeData> nodeLookup = new Dictionary<string, StageNodeRuntimeData>();
private string currentNodeId;
```

추가할 주요 메서드:

```csharp
public StageNodeRuntimeData FindNode(string nodeUid);
public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes();
public void SelectNode(string nodeUid);
public void NotifyNodeCompleted(string nodeUid);
```

### Step 3. BuildStageRun 교체

기존 `BuildStageRun()`은 선형 리스트를 만든다.

```text
Start -> Middle -> Middle -> ... -> Boss
```

이를 레이어별 DAG 생성으로 바꾼다.

```text
Start
-> 여러 중간 노드
-> 여러 중간 노드
-> Boss
```

생성 후에는 모든 노드가 유효한 연결을 가지는지 검증한다.

### Step 4. StageManager 자동 이동 제거

`StageManager.CompleteCurrentNode()`에서 `MoveToNextNode()` 호출을 제거한다.

대신 현재 노드 완료만 알린다.

```csharp
StageRouteManager.Instance.NotifyNodeCompleted(currentNodeData.NodeUid);
```

이 변경으로 인해 다음 노드 선택은 UI와 `StageRouteManager`가 담당하게 된다.

### Step 5. StageMapUI 추가

새 UI 컴포넌트를 추가한다.

역할:

- 전체 맵 노드 표시
- 연결선 표시
- 완료/현재/선택 가능/잠김 상태 표시
- 선택 가능한 노드 클릭 처리

노드 상태는 다음 정도로 나눌 수 있다.

```text
Completed
Current
Selectable
Locked
Boss
```

### Step 6. SaveData 변경

`StageSaveData`를 `currentNodeId` 중심으로 바꾼다.

기존 저장 파일과의 호환이 필요하다면 다음 전략을 쓸 수 있다.

- `currentStageNumber`는 남겨둔다.
- 새 필드 `currentNodeId`를 추가한다.
- 로드 시 `currentNodeId`가 비어 있으면 기존 선형 방식으로 복구하거나 새 런을 시작한다.

### Step 7. Reward Flow 연결

전투 노드는 전투 승리 후 바로 완료 처리하지 않고, 보상 선택이 끝난 뒤 완료 처리하는 것이 좋다.

```text
Battle Clear
-> Reward UI
-> Reward Selected
-> CompleteCurrentNode()
-> Next Node Selection
```

이렇게 해야 플레이어가 전투 결과를 받고 난 다음 경로 선택을 할 수 있다.

## 10. Why This Structure Is Better

이 구조가 좋은 이유는 역할 분리가 명확하기 때문이다.

`StageRouteManager`는 맵과 진행 상태를 담당한다. 어떤 노드가 어디에 연결되어 있는지, 현재 어느 노드에 있는지, 다음에 무엇을 선택할 수 있는지를 안다.

`StageManager`는 노드 실행을 담당한다. 전투, 상점, 보상, 이벤트 같은 실제 게임플레이를 처리하지만, 다음 경로를 결정하지 않는다.

`StageMapUI`는 선택을 담당한다. 맵을 보여주고, 선택 가능한 노드를 클릭할 수 있게 만들며, 선택 결과를 `StageRouteManager`에 전달한다.

이 분리는 다음 장점을 만든다.

1. 기능 확장이 쉽다.
   - 엘리트 노드, 휴식 노드, 랜덤 이벤트, 잠긴 노드, 특별 보상 노드를 추가해도 진행 시스템 전체를 흔들 필요가 적다.

2. 테스트가 쉬워진다.
   - 맵 생성은 `StageRouteManager`만 테스트하면 된다.
   - 노드 실행은 `StageManager`와 각 `StageNodeBehaviour`만 보면 된다.
   - UI는 선택 가능 상태 표시와 클릭 처리만 검증하면 된다.

3. 세이브/로드가 명확해진다.
   - 현재 위치가 `currentNodeId`로 명확하게 표현된다.
   - 생성된 맵과 완료 상태를 그대로 복원할 수 있다.

4. 게임 디자인 자유도가 커진다.
   - 특정 층에 상점을 강제로 배치할 수 있다.
   - 엘리트 노드가 많은 위험 경로와 보상이 많은 안전 경로를 만들 수 있다.
   - 여러 분기가 보스, 휴식 지점, 이벤트 지점으로 합쳐지는 구조를 만들 수 있다.

5. 현재 프로젝트 구조와도 잘 맞는다.
   - 이미 `StageNodeDefinition`과 `StageNodeBehaviour`로 노드 실행이 분리되어 있다.
   - 따라서 노드 실행 시스템을 새로 만들 필요 없이, 루트 생성과 선택 진행 방식만 바꾸면 된다.

## 11. Recommended First Milestone

처음부터 완성형 맵 UI까지 만들기보다는, 다음 최소 목표를 먼저 구현하는 것이 좋다.

```text
1. 런 시작 시 DAG 노드 데이터 생성
2. 콘솔 또는 임시 UI로 선택 가능한 다음 노드 확인
3. 노드 선택 API로 전투 노드 실행
4. 전투 완료 후 다음 노드 목록이 갱신되는지 확인
5. 보스까지 도달하면 런 클리어 이벤트 발생
```

이 단계가 안정화된 뒤에 시각적인 맵 UI, 연결선, 애니메이션, 노드 상태 표시를 붙이는 편이 안전하다.

## 12. Summary

현재 선형 구조는 단순한 스테이지 진행에는 적합하지만, 로그라이크식 선택형 맵에는 맞지 않는다. 필요한 구조는 단순 트리보다 레이어 기반 DAG다.

레이어 기반 DAG는 다음을 모두 만족한다.

- 분기와 합류를 표현할 수 있다.
- 기존 `StageNodeDefinition` 기반 실행 구조를 재사용할 수 있다.
- `depth` 기준으로 기존 난이도/보상 계산을 이어갈 수 있다.
- 맵 UI 배치가 쉽다.
- 세이브/로드에서 현재 위치와 맵 상태를 명확히 복원할 수 있다.

따라서 앞으로의 구현 방향은 `currentStage + 1` 진행을 제거하고, `currentNodeId`와 `childNodeIds` 기반 선택형 진행으로 전환하는 것이다.
