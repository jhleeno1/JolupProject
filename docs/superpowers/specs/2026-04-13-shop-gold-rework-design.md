# Shop/Gold Rework Design

날짜: 2026-04-13
프로젝트: `JolupProject`
범위: 골드, 상점, 보상 적용, 저장/로드, 상점 UI 갱신, 상점 단계화
방식: `1차(핵심 구조)` + `2차(UI·밸런싱)` 단계형 스펙

## 1. 목적

현재 상점/골드 시스템은 프로토타입으로는 동작하지만 다음 문제가 있다.

- 상점 상품이 노드 상태로 확정되지 않아 저장/로드 후 재현성이 없다.
- 골드와 상점 상태가 런 저장 데이터에 통합되어 있지 않다.
- `RewardData`와 `ShopOfferData`의 책임이 섞여 있다.
- 보상 적용이 "적용 가능한지"와 "실제로 적용한다"로 분리되어 있지 않다.
- 상점 UI가 `OnGoldChanged`를 구독하지 않아 실시간 반응 구조가 약하다.
- 상점 풀은 단계별 규칙 없이 단일 fallback 풀에 가깝다.

이 문서의 목적은 위 문제를 해결하는 구현 명세와 Codex 작업 프롬프트를 제공하는 것이다.

## 2. 설계 원칙

`karpathy-codex` 기준으로 다음을 지킨다.

- 가장 작은 구조 변경으로 현재 문제를 직접 해결한다.
- 1차는 저장 가능성, 재현성, 무효 구매 방지에만 집중한다.
- 2차는 1차 구조 위에 UI 반응성과 밸런싱 데이터만 얹는다.
- 추상화는 필요 최소한만 도입한다.
- 기존 프로젝트 스타일과 Unity ScriptableObject 중심 패턴을 유지한다.

## 3. 비목표

이번 스펙은 다음을 포함하지 않는다.

- 완전한 상점 리롤 시스템 구현
- 쿠폰, 할인, 세금, 희귀도 연출 등 고급 메타 기능
- 영구 성장 메타 시스템
- 완전한 서비스 계층 분리나 대규모 아키텍처 재작성

## 4. 현재 문제 요약

### 4.1 런타임 확정 상태 부재

현재 상점은 노드 진입 시마다 무작위 상품을 새로 생성한다. 이 결과는 노드 상태에 저장되지 않는다. 따라서 저장/로드, 디버깅, QA 재현, 밸런싱 검증이 어렵다.

### 4.2 세이브 모델 부족

골드와 상점 구매 상태가 세이브 데이터에 포함되지 않는다. 이어하기 시 경제 상태가 깨진다.

### 4.3 데이터 책임 혼합

`RewardData`는 효과 정의이고, `ShopOfferData`는 판매 정책이어야 한다. 현재는 `ShopOfferData`가 얇은 래퍼라 이후 확장이 어렵다.

### 4.4 보상 적용 계약 부재

현재는 구매 시 먼저 골드를 차감하고 바로 효과를 적용한다. 효과 적용이 불가능한 상황에서도 소비가 일어날 수 있다.

### 4.5 UI 반응 구조 부족

UI는 상점 갱신 시 수동으로 다시 그려진다. 골드 변화를 기준으로 자동 갱신되지 않는다.

### 4.6 상점 단계화 부재

보상은 스테이지별 테이블이 있으나 상점은 사실상 단일 풀이다. 진행도에 맞춘 풀 구성과 가중치 조정이 어렵다.

## 5. 목표 상태

최종적으로 시스템은 다음을 만족해야 한다.

- 상점 노드에 진입한 순간 상품 목록이 확정되고 저장된다.
- 저장/로드 후 같은 상점 노드는 같은 상품과 같은 구매 상태를 복구한다.
- 골드가 런 세이브 데이터에 포함되고 이어하기 시 정확히 복원된다.
- 상점 상품 데이터는 판매 정책을, 보상 데이터는 효과를 담당한다.
- 구매 전에 `CanApplyReward`를 통해 무효 구매를 차단한다.
- UI는 `OnGoldChanged`를 구독해 구매 가능 상태를 즉시 반영한다.
- 상점 풀은 스테이지/구간에 따라 다르게 선택될 수 있다.

## 6. 1차 스펙: 핵심 구조

1차는 다음 네 문제만 해결한다.

- 골드 저장/복구
- 상점 상품 확정 및 저장/복구
- 판매 정책과 효과 정의 분리
- 무효 구매 방지

### 6.1 1차 범위

- 저장 모델에 경제 데이터 추가
- 저장 모델에 상점 노드 상태 추가
- 상점 진입 시 `ShopNodeState` 생성 또는 복원
- 상품 구매 시 `ShopNodeState` 갱신
- `ShopOfferData` 확장
- 보상 적용 전 유효성 검사 도입

### 6.2 1차 비범위

- `OnGoldChanged` 기반 UI 자동 갱신
- 상점 단계화 테이블
- 리롤
- 할인/쿠폰
- 상점 애니메이션 개선

## 7. 1차 데이터 모델

### 7.1 `EconomySaveData`

위치: `Assets/Script/Save/SaveData.cs`

역할:

- 런 중 경제 상태 저장

필드:

- `int currentGold`

규칙:

- 음수 금지
- 저장 시 `RunEconomyManager.CurrentGold` 반영
- 로드 시 `RunEconomyManager`에 복원

### 7.2 `ShopNodeState`

권장 위치: `Assets/Script/Shop/ShopNodeState.cs`

역할:

- 각 상점 노드의 확정 상태 저장

필드:

- `int stageNumber`
- `string nodeId`
- `bool isVisited`
- `List<string> rolledOfferIds`
- `List<string> purchasedOfferIds`
- `List<ShopOfferStockState> remainingStocks`

설명:

- `rolledOfferIds`: 이 상점에서 노출된 상품 ID 목록
- `purchasedOfferIds`: 이미 구매 완료된 상품 ID 목록
- `remainingStocks`: 상품별 남은 재고

`ShopOfferStockState` 예시 필드:

- `string offerId`
- `int remainingStock`

규칙:

- 첫 진입 전에는 상태가 없을 수 있다.
- 첫 진입 시 무작위 생성 후 바로 상태를 저장한다.
- 로드 후 재진입 시 무작위 생성하지 않고 기존 상태를 사용한다.
- 재고가 0인 상품은 구매 불가로 처리한다.

### 7.3 `ShopOfferData`

위치: `Assets/Script/Rewards/ShopOfferData.cs`

역할:

- 상점이 어떤 정책으로 상품을 노출하고 판매하는지 정의

필수 필드:

- `string offerId`
- `RewardData reward`
- `int baseCost`
- `int stock`
- `int weight`
- `bool isUnique`
- `bool canAppearOncePerRun`
- `List<string> stageTags`

규칙:

- `offerId`는 세이브/로드의 기준 ID이므로 비어 있으면 안 된다.
- `baseCost`는 음수 금지
- `stock`은 최소 1
- `weight`는 0 이상
- `reward`는 null 금지

1차에서는 `stageTags`를 저장만 해도 된다. 실제 선택 규칙에서 적극적으로 쓰는 것은 2차로 넘긴다.

### 7.4 `RewardData`

위치: `Assets/Script/Rewards/RewardData.cs`

역할:

- 구매/선택 시 적용할 효과 정의

1차 원칙:

- 효과 정의는 유지하되 판매 정책 정보는 두지 않는다.
- `rewardType`, `amount`, `secondaryAmount`, `resourceKey`, `title`, `description`, `icon` 정도만 가진다.

### 7.5 `RewardApplicationResult`

권장 위치: `Assets/Script/Rewards/RewardApplicationResult.cs`

역할:

- 보상 적용 가능 여부와 적용 결과를 표현

필드:

- `bool canApply`
- `string failureReason`
- `string successMessage`

규칙:

- 실패 이유는 UI/디버그 텍스트에 재사용 가능해야 한다.
- 1차에서는 단순 데이터 객체면 충분하다.

## 8. 1차 런타임 흐름

### 8.1 상점 진입

`StageManager.ExecuteShopNode(...)` 진입 시 다음 흐름으로 바꾼다.

1. 현재 스테이지와 노드 ID로 `ShopNodeState` 조회
2. 상태가 없으면:
   - 상점 풀에서 상품 후보를 뽑는다.
   - 가중치 또는 기존 랜덤 방식으로 `rolledOfferIds`를 확정한다.
   - 각 상품 재고를 초기화한다.
   - `isVisited = true`로 설정한다.
   - 상태를 런 저장 메모리에 기록한다.
3. 상태가 있으면:
   - `rolledOfferIds` 기반으로 실제 `ShopOfferData` 목록을 복원한다.
   - `purchasedOfferIds`와 `remainingStock`을 반영한다.
4. UI에는 "현재 구매 가능한 상품 목록"만 전달한다.

### 8.2 상품 구매

구매 시 다음 순서를 강제한다.

1. `ShopOfferData`와 현재 `ShopNodeState` 확인
2. 골드 충분 여부 확인
3. 재고 확인
4. 중복 제한 확인
5. `CanApplyReward(reward, context)` 호출
6. 위 조건이 모두 통과하면:
   - 골드 차감
   - `ApplyReward(reward, context)` 수행
   - `ShopNodeState`의 재고 및 구매 기록 갱신
   - UI 갱신

핵심은 `TrySpendGold`보다 앞에서 적용 가능 여부를 확인하는 것이다.

### 8.3 저장/로드

저장 시 포함해야 할 것:

- 현재 골드
- 각 상점 노드의 상태 목록

로드 시 복구해야 할 것:

- `RunEconomyManager`의 현재 골드
- 런타임 상점 상태 저장소

주의:

- 현재 `StageRouteManager.InitializeFromLoad()`가 `ResetRun()`을 호출하므로, 복구 순서가 꼬이지 않게 조정해야 한다.
- 권장 방식은 "초기 리셋 -> 세이브 데이터 복원" 순서를 명시적으로 보장하는 것이다.

## 9. 1차 구현 단위 명세

### 9.1 `SaveData.cs`

변경:

- `EconomySaveData EconomyData` 추가
- `List<ShopNodeState> ShopStates` 또는 `ShopSaveData ShopData` 추가

성공 기준:

- 저장 데이터가 골드와 상점 상태를 포함한다.

### 9.2 `SaveManager.cs`

변경:

- 저장 시 `RunEconomyManager.CurrentGold`를 읽는다.
- 저장 시 현재 상점 노드 상태 목록을 읽는다.
- 로드 시 경제 상태와 상점 상태를 반환한다.

성공 기준:

- 이어하기 시 골드와 상점 상태가 소실되지 않는다.

### 9.3 `RunEconomyManager.cs`

변경:

- `InitializeFromLoad(int gold)` 또는 `SetGoldFromSave(int gold)` 추가

성공 기준:

- 새 게임과 이어하기 경로 모두에서 골드가 일관되게 설정된다.

### 9.4 상점 상태 저장소

권장 신규 파일:

- `Assets/Script/Shop/RunShopStateRepository.cs`

역할:

- `ShopNodeState`를 런타임 메모리에서 조회/추가/수정

필수 메서드:

- `ShopNodeState GetOrCreateState(int stageNumber, string nodeId, ShopPoolData pool)`
- `bool TryGetState(int stageNumber, string nodeId, out ShopNodeState state)`
- `List<ShopNodeState> ExportStates()`
- `void ImportStates(List<ShopNodeState> states)`

이유:

- `StageManager`에 모든 상점 상태 로직을 몰아넣지 않기 위해서다.
- 다만 서비스 계층 과설계는 피하고, 저장소 수준으로만 유지한다.

### 9.5 `StageManager.cs`

변경:

- 상점 진입 시 `GenerateRandomShopOptions()`를 바로 쓰지 않고 `ShopNodeState` 기준으로 상품을 확정/복원
- 구매 시 `CanApplyReward`를 먼저 확인
- 구매 성공 시 상태와 UI를 갱신

성공 기준:

- 같은 상점 노드에 재진입하거나 저장/로드해도 상품 구성이 유지된다.
- 적용 불가 보상은 구매되지 않는다.

### 9.6 `ShopOfferData.cs`

변경:

- 판매 정책 필드 추가
- `rewardData` 이름은 `reward`로 정리하는 것을 권장

성공 기준:

- 상점 자산만 보고도 판매 규칙이 보인다.

### 9.7 보상 적용 계약

권장 신규 메서드:

- `RewardApplicationResult CanApplyReward(RewardData rewardData)`
- `RewardApplicationResult ApplyReward(RewardData rewardData)`

권장 위치:

- 초기에는 `StageManager` 내부 private 메서드로 두는 것이 가장 단순하다.
- 2차 이후 복잡해지면 전용 적용기 추출을 검토한다.

성공 기준:

- 돈만 빠지고 효과가 없는 구매가 발생하지 않는다.

## 10. 2차 스펙: UI·밸런싱

2차는 1차 구조를 전제로 다음을 추가한다.

- 골드 이벤트 기반 UI 갱신
- 상품 버튼의 구매 가능 상태 실시간 반영
- 스테이지/구간별 상점 풀 분기
- 상점 가중치와 출현 규칙 데이터화

### 10.1 2차 범위

- `RewardUIManager`가 `RunEconomyManager.OnGoldChanged` 구독
- `RewardButtonUI`가 골드 변화에 따라 interactable 상태 재평가
- `ShopStageTable` 또는 `ShopPoolResolver` 추가
- 상점 출현 규칙에 `weight`, `stageTags`, `isUnique`, `canAppearOncePerRun` 반영

### 10.2 2차 데이터 모델

#### `ShopStageRange`

- `int minStage`
- `int maxStage`
- `ShopPoolData pool`

#### `ShopStageTable`

- `List<ShopStageRange> ranges`
- `ShopPoolData fallbackPool`

역할:

- 현재 스테이지에 맞는 상점 풀 반환

### 10.3 2차 UI 흐름

1. 상점 팝업이 열리면 현재 gold를 표시
2. `OnGoldChanged` 구독 시작
3. gold 변경 시:
   - 헤더 gold 텍스트 갱신
   - 각 버튼의 구매 가능 여부 재평가
4. 팝업 닫힐 때 구독 해제

주의:

- 구독 해제를 누락하면 stale callback 문제가 생긴다.

### 10.4 2차 상품 선택 규칙

상품 롤링 시 다음 순서를 권장한다.

1. 현재 스테이지에 맞는 `ShopPoolData` 선택
2. `canAppearOncePerRun`과 `isUnique` 필터 적용
3. stage tag 조건 필터 적용
4. weight 기반 추첨
5. `drawCount`만큼 중복 없이 선택

### 10.5 2차 성공 기준

- gold가 바뀌면 UI가 즉시 반응한다.
- 스테이지 구간에 따라 다른 상점 풀이 나온다.
- 유니크/런당 1회 상품이 중복 노출되지 않는다.

## 11. 파일별 권장 변경 목록

1차:

- `Assets/Script/Save/SaveData.cs`
- `Assets/Script/Save/SaveManager.cs`
- `Assets/Script/Core/RunEconomyManager.cs`
- `Assets/Script/Rewards/ShopOfferData.cs`
- `Assets/Script/Stage/StageManager.cs`
- `Assets/Script/Stage/StageRouteManager.cs`
- `Assets/Script/Shop/ShopNodeState.cs` 신규
- `Assets/Script/Shop/RunShopStateRepository.cs` 신규
- `Assets/Script/Rewards/RewardApplicationResult.cs` 신규

2차:

- `Assets/Script/UI/Rewards/RewardUIManager.cs`
- `Assets/Script/UI/Rewards/RewardButtonUI.cs`
- `Assets/Script/Rewards/ShopPoolData.cs`
- `Assets/Script/Rewards/ShopStageTable.cs` 신규
- `Assets/Script/Rewards/ShopStageRange.cs` 신규

## 12. 검증 기준

### 12.1 1차 검증

- 새 게임 시작 시 골드가 0으로 초기화된다.
- 적 처치 후 골드 획득이 저장된다.
- 상점 진입 시 상품이 확정된다.
- 저장 후 로드해도 같은 상점 노드에서 같은 상품이 나온다.
- 구매한 상품은 다시 구매되지 않거나 재고가 감소해 반영된다.
- 적용 불가 보상은 구매 버튼 또는 구매 처리에서 차단된다.

### 12.2 2차 검증

- 상점이 열려 있는 동안 gold 변경 시 헤더 텍스트가 즉시 바뀐다.
- gold 부족 상태에서 버튼이 비활성화된다.
- gold 획득 후 버튼이 자동 활성화된다.
- 스테이지 구간에 따라 상점 풀이 달라진다.

## 13. 구현 순서

권장 구현 순서는 아래와 같다.

1. 세이브 모델에 경제/상점 상태 추가 -> verify: 저장 데이터에 gold/shop state가 포함되는지 확인
2. 런타임 상점 상태 저장소 추가 -> verify: 첫 진입과 재진입에서 동일 상태가 나오는지 확인
3. `ShopOfferData` 판매 정책 확장 -> verify: 자산에서 ID/cost/stock/weight를 읽을 수 있는지 확인
4. `CanApplyReward` / `ApplyReward` 분리 -> verify: 무효 구매가 차단되는지 확인
5. 상점 UI를 상태 기반으로 갱신 -> verify: 구매 후 상태/재고가 반영되는지 확인
6. `OnGoldChanged` 구독 UI 추가 -> verify: gold 변화가 즉시 버튼 상태에 반영되는지 확인
7. `ShopStageTable` 추가 -> verify: stage별 다른 shop pool이 선택되는지 확인

## 14. Codex 작업 시 주의사항

- 현재 프로젝트는 Unity 기반이며 `ScriptableObject` 데이터 패턴을 이미 사용한다.
- 불필요한 서비스 계층 확장은 피한다.
- `ShopNodeState`와 세이브 모델을 먼저 도입하고 UI는 그 위에 얹는다.
- 1차와 2차를 한 번에 뒤섞지 않는다.
- 기존 저장 로직과 `StageRouteManager.InitializeFromLoad()`의 호출 순서 충돌을 먼저 해결한다.

## 15. Codex Prompt: 1차 구현

아래 프롬프트는 Codex에게 1차 구현을 맡길 때 사용한다.

```md
JolupProject의 상점/골드 구조를 1차 스펙 기준으로 구현하라.

목표:
- 골드를 세이브/로드한다.
- 상점 상품을 노드 상태로 확정하고 세이브/로드한다.
- ShopOfferData를 판매 정책 중심으로 확장한다.
- Reward 적용을 CanApply / Apply 두 단계로 분리해 무효 구매를 막는다.

반드시 지킬 조건:
- 과한 아키텍처 재설계 금지
- 기존 Unity ScriptableObject 패턴 유지
- 1차 범위만 구현하고 UI 이벤트 구독/상점 단계화는 하지 말 것
- 저장/로드 후 같은 상점 노드에서 같은 상품이 복구되어야 함
- 새 파일은 필요한 최소 수만 추가할 것

핵심 구현 요구:
1. SaveData에 EconomySaveData와 ShopNodeState 저장 구조를 추가
2. SaveManager가 gold와 shop states를 저장/로드하도록 수정
3. RunEconomyManager에 save load 초기화 메서드 추가
4. ShopNodeState 및 런타임 저장소 추가
5. StageManager의 상점 진입 로직을 state 기반으로 변경
6. 구매 시 CanApplyReward -> SpendGold -> ApplyReward -> state update 순서 보장
7. ShopOfferData에 offerId, reward, baseCost, stock, weight, isUnique, canAppearOncePerRun, stageTags 추가

검증:
- 저장 전/후 gold 유지 확인
- 저장 전/후 shop offers 유지 확인
- 구매 후 재진입 시 구매 상태 유지 확인
- 적용 불가 보상은 gold가 차감되지 않는지 확인

작업 방식:
1. 관련 파일 읽고 현재 저장/상점 흐름을 요약
2. 최소 변경 설계 제시
3. 코드 수정
4. 가능한 검증 수행
5. 변경 파일과 남은 리스크 보고
```

## 16. Codex Prompt: 2차 구현

아래 프롬프트는 1차 완료 후 2차 구현에 사용한다.

```md
JolupProject의 상점/골드 구조를 2차 스펙 기준으로 확장하라.

전제:
- 1차 구현이 완료되어 gold save/load, shop node state, CanApply/Apply 분리가 이미 존재해야 한다.

목표:
- 상점 UI가 OnGoldChanged를 구독해 즉시 갱신되도록 한다.
- ShopStageTable 또는 ShopPoolResolver를 추가해 stage별 상점 풀을 선택한다.
- ShopOfferData의 weight, stageTags, isUnique, canAppearOncePerRun을 실제 선택 규칙에 반영한다.

반드시 지킬 조건:
- 1차 구조를 무너뜨리지 말 것
- UI 변경은 상점 관련 범위만 국소적으로 수정할 것
- 과한 generic abstraction 금지
- stale event subscription이 생기지 않게 구독/해제를 명확히 처리할 것

핵심 구현 요구:
1. RewardUIManager가 shop popup 표시 중 OnGoldChanged를 구독하도록 수정
2. gold 변경 시 header gold text와 버튼 interactable 상태를 다시 계산
3. ShopStageTable 또는 ShopPoolResolver 추가
4. StageManager.ResolveShopPool이 stage 기반으로 동작하도록 수정
5. 상품 롤링 시 weight/stageTags/isUnique/canAppearOncePerRun을 반영

검증:
- shop popup이 열린 상태에서 gold 변경 시 UI 즉시 갱신
- stage 구간별 다른 pool 선택
- unique/run-once offer가 중복 노출되지 않음

작업 방식:
1. 1차 구조를 먼저 읽고 의존 관계 요약
2. 최소 변경으로 UI 이벤트 갱신 추가
3. 상점 단계화 데이터 구조 추가
4. 검증
5. 변경 파일과 남은 리스크 보고
```

## 17. 리스크와 판단 기준

- `StageNodeRuntimeData`에 직접 상점 상태를 넣을지, 별도 `ShopNodeState`로 분리할지는 구현자가 흔들릴 수 있다.
권장 판단: 저장/로드와 도메인 책임을 생각하면 별도 `ShopNodeState`가 더 안전하다.

- `CanApplyReward`를 어디에 둘지 애매할 수 있다.
권장 판단: 1차는 `StageManager` 내부 메서드로 두고, 2차 이후 복잡해질 때만 분리한다.

- `offerId`와 ScriptableObject asset name을 같은 것으로 쓸지 별도 필드로 둘지 애매할 수 있다.
권장 판단: 세이브 안정성을 위해 별도 `offerId` 필드를 둔다.

## 18. 최종 요약

1차는 상점을 "랜덤 UI"가 아니라 "저장 가능한 런타임 상태"로 바꾸는 작업이다.
2차는 그 상태를 기반으로 UI 반응성과 단계별 밸런싱 규칙을 얹는 작업이다.

이 순서를 지키면 현재 프로젝트 규모에 비해 과하지 않으면서도,
저장/로드, 재현성, 디버깅, 밸런싱 확장성 문제를 동시에 정리할 수 있다.
