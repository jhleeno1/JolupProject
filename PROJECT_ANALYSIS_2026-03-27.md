# JolupProject Analysis

# JolupProject 분석

날짜: 2026-03-27
범위: `/home/sengbeoman/Documents/GitHub/JolupProject/Assets`

## 요약

현재 프로젝트는 두 개의 연결된 레이어로 구성된 플레이 가능한 프로토타입으로 보입니다.

- `Assets/Script/Test`를 중심으로 한 턴제 전투 프로토타입
- `Assets/Script/TestStage`를 중심으로 한 로그라이크 스타일 스테이지 진행 프로토타입

핵심 게임플레이 루프는 이미 부분적으로 연결되어 있습니다.

- 전투 시작 및 턴 순서는 `Assets/Script/Test/TestLogic.cs`에서 처리됩니다.
- 유닛 상태 및 스탯 성장은 `Assets/Script/Test/Unit.cs`에서 처리됩니다.
- 스테이지 생성, 노드 진입, 전투/보상 흐름, 스테이지 진행은 `Assets/Script/TestStage/StageManager.cs`에서 처리됩니다.
- 보상 팝업 흐름은 `Assets/Script/TestStage/RewardUIManager.cs`에서 처리됩니다.
- 유물(Relic) 발동 시점은 `Assets/Script/Test/RelicManager.cs`에서 처리됩니다.

이는 프로젝트가 단순한 목업(mockup) 수준을 넘어섰다는 것을 의미합니다. 이미 작동하는 프로토타입 루프를 갖추고 있습니다. 현재 주요 과제는 "이것이 작동할 수 있는가?"가 아니라 "이 프로토타입을 어떻게 더 깔끔하고 확장 가능한 콘텐츠를 갖춘 게임 구조로 만들 것인가?"입니다.

## 현재 구조

### 1. 전투 레이어

주요 파일:

- `Assets/Script/Test/TestLogic.cs`
- `Assets/Script/Test/Unit.cs`
- `Assets/Script/Test/Unit_Player.cs`
- `Assets/Script/Test/Unit_Enemy.cs`
- `Assets/Script/Test/Action.cs`
- `Assets/Script/Test/ActionInstance.cs`
- `Assets/Script/Test/TestLogicUI.cs`
- `Assets/Script/Test/UI/DeckActionButton.cs`

이미 구현된 내용:

- 아군 및 적 생성
- 속도(speed) 기반 턴 순서
- UI를 통한 플레이어 행동 선택
- 적의 공격/방어 행동 자동 선택
- 피해, 방어, 보호막, 피로, 흐름(flow) 처리
- 전투 클리어 및 전투 종료 이벤트
- 유물 및 기타 시스템을 위한 이벤트 훅(hook)

관련 코드 참조:

- `Assets/Script/Test/TestLogic.cs:26`
- `Assets/Script/Test/TestLogic.cs:177`
- `Assets/Script/Test/Unit.cs:103`
- `Assets/Script/Test/Unit.cs:121`
- `Assets/Script/Test/TestLogicUI.cs:72`

### 2. 스테이지 레이어

주요 파일:

- `Assets/Script/TestStage/StageManager.cs`
- `Assets/Script/TestStage/StageNodeDefinition.cs`
- `Assets/Script/TestStage/BattleStageNodeDefinition.cs`
- `Assets/Script/TestStage/RewardSelectionStageNodeDefinition.cs`
- `Assets/Script/TestStage/StageNodeGenerationTable.cs`
- `Assets/Script/TestStage/MapManager.cs`

이미 구현된 내용:

- 게임 한 판(Run) 초기화
- 시드(seed) 기반 무작위성을 이용한 스테이지 경로 생성
- 스테이지 노드 진입 및 실행
- 전투 노드 처리
- 보상 노드 처리
- 스테이지 클리어 진행
- 마지막 스테이지 / 보스 스테이지 구조

관련 코드 참조:

- `Assets/Script/TestStage/StageManager.cs:67`
- `Assets/Script/TestStage/StageManager.cs:114`
- `Assets/Script/TestStage/StageManager.cs:138`
- `Assets/Script/TestStage/StageManager.cs:223`
- `Assets/Script/TestStage/StageNodeDefinition.cs:14`

### 3. 데이터 기반 콘텐츠

현재 데이터 폴더:

- `Assets/ScriptableData/Action`
- `Assets/ScriptableData/Unit`
- `Assets/ScriptableData/Relic`
- `Assets/ScriptableData/Rewards`

강점:

- 행동, 유닛, 유물, 보상이 이미 스크립터블(scriptable) 방식으로 구현됨
- 이는 콘텐츠 확장 및 밸런싱을 위한 강력한 기반이 됨
- 프로젝트는 이미 적재적소에 `ScriptableObject`를 사용하고 있음

## 현재 좋은 점

- 전투 프로토타입은 전투 아이디어를 테스트하기에 충분히 기능적입니다.
- 스테이지 진행 레이어는 이미 전투와 연결되어 있습니다.
- 보상 및 유물 발동이 단순히 시각적으로만 흉내 낸 것이 아니라 시스템 레벨에서 통합되어 있습니다.
- 프로젝트는 이미 여러 중요한 영역에서 데이터 기반(data-driven)으로 작동합니다.
- 코드는 단편적인 실험이 아닌, 실제 게임플레이 방향성을 제시합니다.

## 주요 문제점

## 1. 런타임 게임 로직이 여전히 "Test" 코드에 남아있음

가장 큰 구조적 문제는 실제 런타임 전투 시스템이 여전히 `Assets/Script/Test` 아래에 위치한다는 것입니다.

예시:

- `Assets/Script/Test/TestLogic.cs`
- `Assets/Script/Test/TestRule.cs`
- `Assets/Script/Test/DebugConsole.cs`

이것이 왜 중요한가:

- 프로토타입과 실제 게임 런타임이 뒤섞여 있습니다.
- 어떤 스크립트가 실제 제품 로직이고 어떤 것이 임시 실험용인지 구별하기 어려워집니다.
- 스테이지 흐름이 테스트 레이어 코드에 직접 의존하기 때문에 향후 리팩터링이 더 위험해집니다.

가장 중요한 의존성:

- `Assets/Script/TestStage/StageManager.cs:114`가 `TestLogic.Instance`에 직접 의존합니다.

권장 사항:

- 전투 런타임 코드를 `Test` 폴더 밖의 실제 전투 시스템 폴더로 승격시키세요.
- 실제 디버깅 헬퍼 스크립트만 명확하게 분리된 테스트/디버그 폴더에 유지하세요.

## 2. 스테이지 시스템이 전투 구현에 너무 강하게 결합되어 있음

`StageManager`가 전투가 내부적으로 어떻게 실행되는지에 대해 너무 많이 알고 있습니다.

예시:

- `TestLogic.Instance`에 직접 접근
- `testLogic.field.allies`에 직접 접근
- `ChangeEnemy(enemyData, restartBattle: true)`를 통한 직접적인 전투 재시작

관련 참조:

- `Assets/Script/TestStage/StageManager.cs:114`
- `Assets/Script/TestStage/StageManager.cs:197`
- `Assets/Script/TestStage/StageManager.cs:210`

이것이 왜 중요한가:

- 나중에 전투 아키텍처를 변경하면 스테이지 진행 코드도 변경해야 합니다.
- 재사용성을 제한하고 버그를 격리하기 어렵게 만듭니다.

권장 사항:

- 스테이지 진행과 전투 런타임 사이에 더 깔끔한 인터페이스를 추가하세요.
- 예시 방향: `BattleManager.StartBattle(BattleContext context)` 및 `BattleManager.GetLivingParty()`

## 3. 파티 구조가 여전히 프로토타입 수준임

전투 필드는 아군/적 목록을 사용하지만, 시작 로직은 여전히 본질적으로 1대1 전투입니다.

관련 참조:

- `Assets/Script/Test/TestLogic.cs:33`
- `Assets/Script/Test/TestLogic.cs:68`
- `Assets/Script/Test/TestLogic.cs:231`

부족한 점:

- 다중 유닛 아군 파티 설정
- 다중 적과의 조우
- 타겟 선택 규칙
- 전열/후열 또는 위치 로직
- 소환/증원/웨이브 구조에 대한 명확한 처리

이것이 왜 중요한가:

- 게임의 성장을 염두에 둔다면, 파티 구조는 초기에 안정화되어야 합니다.
- 버프, 도발, 진형, AI, 광역 공격, 지원 유닛 등 많은 미래 시스템이 여기에 의존합니다.

## 4. 플레이어 행동 UX가 기초적인 수준임

현재 행동 UI는 작동하지만, 여전히 프로토타입입니다.

관련 참조:

- `Assets/Script/Test/TestLogicUI.cs:72`
- `Assets/Script/Test/TestLogicUI.cs:93`
- `Assets/Script/Test/UI/DeckActionButton.cs:42`

부족한 점:

- 장착된 행동 제거
- 장착된 행동 순서 변경
- 계획된 총 비용의 명확한 표시
- 턴별 유효성 검사 피드백
- 더 나은 적 의도 표시
- 단일 텍스트 필드를 대체하는 더 나은 전투 로그 기록

현재 동작이 시사하는 바:

- 플레이어는 행동을 추가하고 실행 버튼을 누를 수 있습니다.
- 하지만 일단 행동이 대기열에 들어가면 제어할 수 있는 방법이 거의 없습니다.

## 5. 보상 및 메타 프로그레션이 아직 완성되지 않음

보상은 존재하지만, 일부 보상 유형은 여전히 플레이스홀더(placeholder) 상태입니다.

관련 참조:

- `Assets/Script/TestStage/StageManager.cs:430`
- `Assets/Script/TestStage/RewardData.cs:14`

주목할 만한 격차:

- `ResourcePlaceholder`가 실제 경제나 게임 한 판(run)의 자원 모델에 연결되어 있지 않습니다.

부족한 점:

- 화폐/자원 모델
- 게임 한 판(run)의 인벤토리 모델
- 계획된 경우, 영구적인 진행도 모델
- 유물, 업그레이드, 스테이지 상태를 위한 명확한 게임 한 판(run) 상태 저장소

## 6. 저장/불러오기 및 게임 이어하기 기능이 없음

스테이지 한 판(run)은 시드(seed)를 기반으로 메모리에서 생성되지만, 아직 저장/불러오기 레이어가 없습니다.

관련 참조:

- `Assets/Script/TestStage/StageManager.cs:223`

부족한 점:

- 현재 게임 한 판(run)의 직렬화(serialization)
- 시드(seed) 영속성
- 현재 노드 완료 상태
- 소유한 유물 영속성
- 파티 상태 영속성
- 필요한 경우, 중단 후 전투 복구

## 7. 유물 시스템은 훅(hook)은 있지만, 소유권 규칙이 필요함

이벤트 발동 구조는 괜찮지만, 이를 둘러싼 생명주기(lifecycle)는 아직 미흡합니다.

관련 참조:

- `Assets/Script/Test/RelicManager.cs:36`
- `Assets/Script/Test/RelicManager.cs:77`
- `Assets/Script/Test/RelicManager.cs:92`

부족한 점:

- 명확한 유물 획득 경로 흐름
- 중복 유물 규칙
- 유물 제거 규칙
- 전투와 게임 한 판(run)을 넘어선 유물 영속성
- 소유한 유물을 볼 수 있는 UI 레이어

## 권장되는 다음 우선순위

### 우선순위 1. 프로토타입 코드와 실제 런타임 코드 분리

이것을 가장 먼저 하세요.

목표:

- 전투 런타임 클래스를 `Assets/Script/Test` 밖으로 이동
- 디버그 유틸리티만 별도의 디버그/테스트 영역에 유지
- 필요한 경우 주요 클래스 이름을 실제 제품용 이름으로 변경

왜 가장 먼저 해야 하는가:

- 모든 미래 시스템이 더 깔끔한 경계에 의존하기 때문입니다.

### 우선순위 2. 실제 전투 런타임 API 공식화

목표:

- 직접적인 `StageManager -> TestLogic` 결합을 명시적인 전투 인터페이스로 대체
- 전투 시작/결과 컨텍스트 객체 도입

예시 방향:

- `BattleManager.StartBattle(BattleContext context)`
- `BattleManager.OnBattleFinished`
- `RunManager.GetCurrentParty()`

### 우선순위 3. 파티 및 조우 구조 확장

목표:

- 여러 명의 아군
- 여러 명의 적
- 더 나은 타겟 로직
- 웨이브/증원 지원

이유:

- 이것이 프로토타입이 확장 가능한 전투 게임으로 발전하는 지점입니다.

### 우선순위 4. 플레이어 전투 UI 업그레이드

목표:

- 계획된 행동 제거
- 비용 미리보기
- 의도 미리보기
- 더 나은 전투 로그
- 더 강력한 스테이지/전투 HUD

### 우선순위 5. 게임 한 판(Run) 데이터 및 영속성 추가

목표:

- 화폐
- 유물
- 업그레이드
- 현재 스테이지
- 시드(Seed)
- 파티 상태

이것은 반복적인 게임 플레이가 실제 게임 모드처럼 느껴지게 하려면 필요한 최소한의 요소입니다.

## 제안하는 폴더 구조 방향

하나의 가능한 정리 방향:

```text
Assets/Script/Battle/
Assets/Script/Battle/UI/
Assets/Script/Stage/
Assets/Script/Run/
Assets/Script/Relics/
Assets/Script/Debug/
```

가능한 이동:

- `TestLogic` -> `BattleManager`
- `TestLogicUI` -> `BattleUIController`
- `TestRule` -> 디버그 전용 조우 테스트 스크립트

## 즉각적인 TODO 후보

프로젝트를 효율적으로 개선하는 것이 목표라면, 다음 작업들이 가장 실용적인 다음 단계입니다.

1. `TestLogic`을 테스트용이 아닌 전투 런타임 클래스로 리팩터링하세요.
2. 파티/유물/자원 상태를 담을 `RunManager` 또는 동등한 홀더를 도입하세요.
3. 스테이지와 전투 간의 직접적인 결합을 전투 시작 인터페이스로 대체하세요.
4. 다중 아군 및 다중 적을 위한 파티 지원을 추가하세요.
5. 실행 전에 계획된 행동을 편집할 수 있도록 전투 UI를 개선하세요.
6. 플레이스홀더 경로 대신 실제 자원 보상 시스템을 구현하세요.
7. 게임 한 판(run) 상태를 위한 기본 저장/불러오기 기능을 추가하세요.

## 최종 평가

이것은 이미 단순한 스케치 이상입니다. 이 프로젝트는 다음과 같은 실제 게임플레이 프로토타입을 갖추고 있습니다.

- 전투 흐름
- 스테이지 흐름
- 보상
- 유물 발동
- 스크립터블 콘텐츠

다음으로 중요한 단계는 무작위적인 기능 확장이 아닙니다. 다음 중요한 단계는 프로젝트가 유지보수하기 더 어려워지지 않으면서 새로운 콘텐츠를 추가할 수 있도록 구조를 정리하는 것입니다.

요약하자면:

- 프로토타입은 유효합니다.
- 시스템 방향은 좋습니다.
- 더 큰 확장을 시작하기 전에 아키텍처에 한 번의 정리 과정이 필요합니다.

## 가장 먼저 검토해야 할 중요 파일

- `Assets/Script/Test/TestLogic.cs`
- `Assets/Script/Test/Unit.cs`
- `Assets/Script/Test/TestLogicUI.cs`
- `Assets/Script/TestStage/StageManager.cs`
- `Assets/Script/TestStage/StageNodeDefinition.cs`
- `Assets/Script/Test/RelicManager.cs`
