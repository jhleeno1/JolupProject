# StageManager 4-way Split Proposal

날짜: 2026-04-15
프로젝트: `JolupProject`
대상 파일: `Assets/Script/Stage/StageManager.cs`
목적: `StageManager`가 현재 너무 많은 책임을 가지고 있으므로, 실제 코드 분리 전에 책임 경계와 분리 방향을 명확히 정의한다.

## 1. 배경

현재 `StageManager`는 "현재 스테이지 노드를 실행한다"는 본래 역할 외에 아래 책임까지 함께 들고 있다.

- 노드 실행 시작 및 완료 처리
  - `ExecuteNode`, `RunCurrentNode`, `CompleteCurrentNode`, `StageClear`, `GameOver`
  - 대략 [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:43) ~ [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:95)
- 전투 진입과 아군 상태 준비
  - `ExecuteBattleNode`, `ResetAlliesForNextBattle`, `PrepareAlliesForBattleStart`, `GetAliveAllies`
  - 대략 [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:110) ~ [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:579)
- 보상 후보 생성, 적용 가능 여부 판정, 실제 적용
  - `ExecuteRewardSelectionNode`, `ResolveRewardPool`, `GenerateRandomRewardOptions`, `HandleRewardSelected`, `CanApplyReward`, `ApplyReward`
  - 대략 [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:137) ~ [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:396)
- 상점 상태 복원, 상품 생성, 구매 검증, 구매 적용, 롤백
  - `ExecuteShopNode`, `ResolveShopPool`, `GenerateRandomShopOptions`, `GetOrInitializeShopState`, `BuildShopOptionsFromState`, `FindOfferById`, `CanPurchaseShopOffer`, `TryPurchaseShopOffer`, `UpdateShopStateAfterPurchase`
  - 대략 [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:178) ~ [StageManager.cs](/C:/Users/seong/Capstone/JolupProject/Assets/Script/Stage/StageManager.cs:526)

이 구조에서는 "노드를 언제 끝내는가", "보상을 어떻게 뽑는가", "상점 구매를 어떻게 검증하는가", "전투 전에 파티를 어떻게 준비하는가"가 한 클래스 안에 섞여 있다. 그래서 수정 포인트가 넓고, 상점이나 보상 규칙을 바꿀 때도 `StageManager` 전체 문맥을 계속 읽어야 한다.

## 2. 분리 목표

이번 제안의 목표는 `StageManager`를 없애는 것이 아니다. 오히려 `StageManager`를 남기되, 역할을 "스테이지 노드 실행 오케스트레이터"로 축소하는 것이다.

목표 상태는 다음과 같다.

- `StageManager`는 현재 노드의 진입, 완료, 이벤트 발행, 다음 노드 이동 연결만 담당한다.
- 전투 연동 규칙은 전투 전용 관리 단위가 가진다.
- 보상 선택 및 적용 규칙은 보상 전용 관리 단위가 가진다.
- 상점 상태와 구매 규칙은 상점 전용 관리 단위가 가진다.
- `StageNodeDefinition`과 `StageNodeBehaviour`는 가능한 한 기존 진입 방식을 유지한다.
- `StageRouteManager`가 이미 맡고 있는 루트 생성과 스테이지 이동 책임은 그대로 둔다.

## 3. 검토한 분리 방식

### 안 A. 노드 타입 기준으로 완전 분리

- 예: `BattleStageManager`, `RewardStageManager`, `ShopStageManager`, `AutoAdvanceStageManager`
- 장점: 이름이 직관적이다.
- 단점: 노드 완료 처리, 현재 노드 추적, 이벤트 발행 같은 공통 오케스트레이션 로직이 여러 곳으로 퍼질 가능성이 크다.

### 안 B. 기술 계층 기준으로 분리

- 예: `StageDomain`, `StageUIBridge`, `StageRepository`, `StageCoordinator`
- 장점: 아키텍처적으로는 가장 깔끔하다.
- 단점: 현재 프로젝트 규모에서는 분리가 과하고, Unity 씬 참조와 런타임 진입 흐름이 오히려 더 복잡해질 수 있다.

### 안 C. 오케스트레이션 1개 + 기능 책임 3개로 분리

- `StageManager`는 남긴다.
- 내부 책임을 전투, 보상, 상점의 3개 관리 단위로 나눈다.
- 장점: 현재 구조와 가장 잘 맞고, 단계적으로 옮기기 쉽다.
- 단점: 최종적으로도 `StageManager`가 완전히 비워지지는 않는다.

권장안은 안 C다.

## 4. 권장 구조: 4개 관리 단위

### 4.1 `StageManager`

역할:

- 현재 노드 실행의 진입점
- 현재 노드 상태 보관
- 노드 완료 처리
- `OnStageFinished`, `OnStageNodeEntered` 이벤트 발행
- `StageRouteManager.MoveToNextNode()` 호출 연결
- 공통 디버그 메시지 전달

남겨둘 책임:

- `ExecuteNode`
- `RunCurrentNode`
- `CompleteCurrentNode`
- `CurrentNodeData`
- `OnStageFinished`, `OnStageNodeEntered`
- `UpdateDebugText`

핵심 원칙:

- `StageManager`는 "무엇을 언제 호출할지"는 알아도, "그 기능 내부 계산이 어떻게 돌아가는지"는 최대한 몰라야 한다.
- 즉, 조정자이되 계산기나 저장소가 되면 안 된다.

### 4.2 `StageBattleFlowManager`

역할:

- 전투 노드 진입 준비
- 적 데이터 해석
- 전투 시작 전 아군 상태 정리
- 전투 종료 콜백을 `StageManager`와 연결

가져갈 책임:

- `ExecuteBattleNode` 내부의 전투 시작 준비 로직
- `ResetAlliesForNextBattle`
- `PrepareAlliesForBattleStart`
- `FullHealLivingAllies` 중 전투/휴식과 직접 연결되는 부분
- `GetAliveAllies` 또는 그에 준하는 파티 조회 유틸

의존 방향:

- `StageBattleFlowManager` -> `BattleManager`
- `StageBattleFlowManager` -> `StageNodeDefinition`
- `StageManager` -> `StageBattleFlowManager`

경계 설명:

- `BattleManager`가 전투 엔진이라면, `StageBattleFlowManager`는 스테이지 쪽에서 전투 엔진을 호출하는 브리지다.
- `StageManager`가 `BattleManager.field.allies`까지 직접 아는 상태는 줄이는 것이 좋다.

### 4.3 `StageRewardFlowManager`

역할:

- 보상 풀 해석
- 보상 후보 생성
- 보상 선택 UI 열기/닫기
- 보상 적용 가능 여부 판정
- 실제 보상 적용

가져갈 책임:

- `ExecuteRewardSelectionNode`
- `ResolveRewardPool`
- `GenerateRandomRewardOptions`
- `HandleRewardSelected`
- `CanApplyReward`
- `ApplyReward`

의존 방향:

- `StageRewardFlowManager` -> `RewardStageTable`
- `StageRewardFlowManager` -> `RewardUIManager`
- `StageRewardFlowManager` -> 파티 상태 조회
- `StageManager` -> `StageRewardFlowManager`

경계 설명:

- 보상은 "선택 UI"와 "도메인 적용"이 붙어 있긴 하지만, 둘 다 결국 같은 흐름의 일부다.
- 그래서 지금 단계에서는 `UI 전용 매니저`와 `도메인 전용 매니저`로 다시 쪼개기보다, 보상 흐름 하나로 묶는 편이 자연스럽다.

### 4.4 `StageShopFlowManager`

역할:

- 상점 풀 해석
- 상점 상태 초기화/복원
- 상품 목록 구성
- 구매 가능 여부 판정
- 구매 적용 및 롤백
- 상점 UI 갱신 루프 관리

가져갈 책임:

- `ExecuteShopNode`
- `ResolveShopPool`
- `GenerateRandomShopOptions`
- `GetOrInitializeShopState`
- `BuildShopOptionsFromState`
- `FindOfferById`
- `CanPurchaseShopOffer`
- `TryPurchaseShopOffer`
- `UpdateShopStateAfterPurchase`
- `GetCurrentGold`

의존 방향:

- `StageShopFlowManager` -> `RewardUIManager`
- `StageShopFlowManager` -> `RunEconomyManager`
- `StageShopFlowManager` -> `RunShopStateRepository`
- `StageShopFlowManager` -> `ShopPoolData`
- `StageShopFlowManager` -> `StageRewardFlowManager` 또는 보상 적용 인터페이스

경계 설명:

- 상점은 단순 UI가 아니라 런 상태, 경제 상태, 보상 적용 규칙을 함께 다루므로 독립 단위 가치가 가장 크다.
- 현재 `StageManager`가 가장 많이 비대해지는 원인도 상점 흐름이다.

## 5. 책임 배치 요약

권장 배치는 아래와 같다.

| 관리 단위                    | 핵심 책임                      | 비핵심으로 두어야 할 것             |
| ------------------------ | -------------------------- | ------------------------- |
| `StageManager`           | 노드 진입, 완료, 이벤트, 다음 노드 연결   | 보상 계산, 상점 상태 계산, 전투 세부 준비 |
| `StageBattleFlowManager` | 전투 진입 준비, 파티 상태 정리, 전투 브리지 | 라우트 진행, 상점 구매, 보상 드로우     |
| `StageRewardFlowManager` | 보상 후보 생성, 선택, 검증, 적용       | 스테이지 이동, 상점 재고 관리         |
| `StageShopFlowManager`   | 상점 상태, 구매 규칙, UI 갱신 루프     | 전투 시작, 보상 전용 규칙 전체        |

## 6. 호출 구조 제안

권장 호출 흐름은 다음과 같다.

1. `StageRouteManager`가 현재 노드를 정하고 `StageManager.ExecuteNode(nodeData)`를 호출한다.
2. `StageManager`는 현재 노드 저장, 이벤트 발행, 공통 상태 초기화만 수행한다.
3. 실제 노드 실행 중:
   - 전투 노드는 `StageBattleFlowManager`
   - 보상 노드는 `StageRewardFlowManager`
   - 상점 노드는 `StageShopFlowManager`
     로 위임한다.
4. 각 관리 단위는 자신의 흐름이 끝났을 때 `StageManager.CompleteCurrentNode()` 또는 그에 준하는 완료 신호만 호출한다.

이 구조의 장점은 `StageNodeBehaviour` 입장에서는 기존처럼 `StageManager`를 진입점으로 쓰되, 내부에서는 세부 책임이 분리된다는 점이다.

## 7. 실제 분리 순서 제안

코드를 당장 나누지 않더라도, 나중에 작업할 때는 아래 순서가 가장 안전하다.

### 1단계. `StageShopFlowManager` 개념부터 분리

이유:

- 현재 가장 많은 상태와 조건 분기가 상점에 몰려 있다.
- `RunEconomyManager`, `RunShopStateRepository`, `RewardUIManager`와의 연결이 가장 복잡하다.
- 먼저 분리하면 `StageManager`의 비대함이 가장 눈에 띄게 줄어든다.

### 2단계. `StageRewardFlowManager` 분리

이유:

- 보상 로직은 상점과 맞닿아 있지만, 상점보다 독립도가 높다.
- 상점이 보상 적용 로직을 재사용할 수 있게 되는 구조를 만들기 쉽다.

### 3단계. `StageBattleFlowManager` 분리

이유:

- 전투 쪽은 메서드 수는 적지만 `BattleManager`와의 결합이 강하다.
- 상점/보상보다 영향 범위가 넓을 수 있으므로 뒤로 미는 편이 안전하다.

### 4단계. `StageManager`를 Facade로 축소

이 단계의 완료 기준:

- `StageManager`에는 노드 오케스트레이션 메서드와 최소한의 공통 상태만 남는다.
- 전투/보상/상점 세부 계산 메서드는 더 이상 남아 있지 않다.

## 8. 무엇은 이번 제안에서 분리하지 않는가

아래는 지금 당장 4개 구조에 넣지 않는 것이 좋다.

- `StageRouteManager`
  - 이미 루트 생성과 스테이지 진행이라는 분명한 책임이 있다.
- `RunEconomyManager`
  - 런 경제 상태 관리 책임이 이미 분리되어 있다.
- `RunShopStateRepository`
  - 상점 런 상태 저장소 역할이 이미 있다.
- `RewardUIManager`
  - UI 렌더링과 입력 처리 역할은 별도 유지가 맞다.

즉, 이번 제안의 핵심은 "새로운 시스템을 많이 만드는 것"이 아니라, `StageManager` 내부에 섞여 있는 책임을 경계 기준으로 다시 묶는 것이다.

## 9. 기대 효과

- 상점 규칙 변경 시 `StageManager` 전체를 읽지 않아도 된다.
- 보상 규칙과 상점 구매 규칙의 재사용 관계가 더 분명해진다.
- 전투 연동 지점이 명확해져서 `BattleManager` 결합을 줄이기 쉬워진다.
- 테스트 관점에서도 "노드 완료", "보상 적용", "상점 구매"를 서로 다른 단위로 검증하기 쉬워진다.
- 이후 `StageManager`가 다시 커지더라도 어디에 책임을 배치해야 하는지 기준이 생긴다.

## 10. 리스크와 주의점

- 너무 빠르게 파일까지 잘게 나누면 Unity 참조와 초기화 지점이 오히려 복잡해질 수 있다.
- 상점과 보상은 서로 연결돼 있으므로, 둘 사이 인터페이스를 무리하게 추상화하면 오히려 가독성이 떨어질 수 있다.
- 전투 쪽은 현재 `BattleManager` 내부 구조를 직접 참조하는 부분이 있어, 분리 자체보다 의존 방향 정리가 더 중요하다.

따라서 추천 방식은 "파일 수를 늘리기 위한 분리"가 아니라 "책임을 명확히 만든 다음 필요한 만큼만 이동"하는 것이다.

## 11. 최종 제안

`StageManager`는 아래 4개 관리 단위 구조로 재정의하는 것이 가장 적절하다.

1. `StageManager`
   - 현재 노드 실행 오케스트레이션과 완료 처리 전담
2. `StageBattleFlowManager`
   - 전투 진입과 파티 준비, 전투 엔진 연동 전담
3. `StageRewardFlowManager`
   - 보상 후보 생성, 선택, 검증, 적용 전담
4. `StageShopFlowManager`
   - 상점 상태, 상품 구성, 구매 검증, 구매 적용 전담

이 안은 현재 코드 구조를 크게 깨지 않으면서도, `StageManager`가 가진 책임을 가장 자연스럽게 4개 축으로 나눌 수 있는 제안이다.
