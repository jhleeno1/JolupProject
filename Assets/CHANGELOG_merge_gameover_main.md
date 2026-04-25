# gameover ↔ main 브랜치 수동 병합 변경 기록

> **병합 일시**: 2026-04-25  
> **대상 브랜치**: `gameover` (e819e5a5) ← `main` (c4c34275)  
> **공통 조상**: 79f8dc68 (타이틀, 로비, 세이브 불러오기 추가)

---

## 배경

두 브랜치가 동일한 조상에서 갈라져 각각 다른 기능을 구현했습니다.

| 브랜치 | 구현 내용 |
|---|---|
| **main** | 전투 정리(`CleanupBattle`) 및 로비 복귀 기능 — `GameStateManager.ReturnToLobby()`에서 모든 매니저를 일괄 정리 |
| **gameover** | 게임 오버 UI, 재시작/허브 복귀 흐름 — `StageManager`가 정리와 상태 전환을 모두 담당 |

두 브랜치 모두 `BattleManager`, `StageManager`, `GameStateManager` 등 핵심 파일을 수정하여 단순 git merge로는 충돌이 발생합니다.

---

## 설계 결정: 상태 전환 책임의 중앙 집중

### 문제
- **main**: `GameStateManager.ReturnToLobby()`가 정리 + 상태 전환을 담당
- **gameover**: `StageManager.ReturnToHubAfterRunEnd()`가 정리 + 상태 전환을 담당

두 접근 모두 작동하지만, 책임이 분산되면 향후 진입점(게임오버 패널, 디버그 콘솔, 설정 메뉴 등)이 늘어날 때 정리 로직이 누락되거나 중복될 위험이 있습니다.

### 결정
> **`GameStateManager`가 모든 상태 전환을 오케스트레이션한다.**

이유:
1. **단일 진입점**: 어디서든 `GameStateManager.ReturnToLobby()`만 호출하면 동일한 정리 절차가 보장됩니다.
2. **의존 방향 정리**: `StageManager` → `GameStateManager` 역방향 호출을 제거하여, 하위 매니저가 상위 매니저의 상태를 조작하는 의존 역전을 방지합니다.
3. **API 세분화 유지**: gameover 브랜치의 세분화된 정리 API(`ClearEnemies`, `ClearAllies`, `StopBattleLoop`, `ClearBattleField`)를 그대로 활용합니다.

---

## 변경 파일 상세

### 1. `GameStateManager.cs` — 상태 전환 오케스트레이터

**추가된 메서드:**

#### `ReturnToLobby()`
인게임에서 로비로 복귀하는 전체 정리 절차를 수행합니다.

```
정리 순서:
1. BattleManager.ClearBattleField(clearAllies: true)  — 유닛 파괴, 코루틴 중단
2. StageRouteManager.StopAllCoroutines()               — 루트 진행 중단
3. StageManager.StopAllCoroutines()                     — 스테이지 진행 중단
4. RunEconomyManager.ResetRun()                         — 골드 초기화
5. RunShopStateRepository.ResetRun()                    — 상점 상태 초기화
6. InventoryManager.ClearInventory()                    — 인벤토리 비우기
7. BattleUIManager.ClearDeckUI()                        — 전투 UI 정리
8. SaveManager.ClearStageProgress()                     — 스테이지 진행 상황만 초기화 (파일 삭제 아님)
9. ChangeState(GameState.Lobby)                         — 로비 상태로 전환
```

**왜 이 순서인가:**
- 전투 리소스를 먼저 해제해야 스테이지 코루틴 중단 시 참조 에러가 발생하지 않습니다.
- 세이브 초기화는 마지막 정리 단계 직전에 수행하여, 모든 매니저가 정리된 상태를 반영합니다.

#### `RestartCurrentRun()`
현재 런을 같은 `StageRunConfiguration`으로 재시작합니다.

- `ReturnToLobby()`와 동일한 정리 절차를 수행한 뒤,
- 기존 런 설정을 `StageRouteManager`에 재적용하고,
- `GameInitializer.InitializeGame(loadFromSave: false)`로 새 게임을 시작합니다.
- 상태는 `InGame`을 유지합니다.

---

### 2. `BattleManager.cs` — 적 데이터 참조 정리

**변경:** `ClearEnemies()`에 `currentEnemyData = null` 추가

**이유:** main 브랜치의 `CleanupBattle()` 에 포함되어 있던 로직입니다. 적 유닛 오브젝트를 파괴할 때 데이터 참조도 함께 초기화하지 않으면, 다음 전투에서 이전 적 데이터가 남아있는 상태가 됩니다.

---

### 3. `StageManager.cs` — 위임 코드 제거

**삭제된 메서드:**
- `ReturnToHubAfterRunEnd()` — GameStateManager.ReturnToLobby()와 중복
- `RestartCurrentRun()` — GameStateManager.RestartCurrentRun()과 중복
- `CleanupRunForHubReturn()` — 정리 로직이 GameStateManager로 이동
- `CleanupRunForRestart()` — CleanupRunForHubReturn()의 단순 래퍼

**변경된 메서드:**
- `HandleRunCleared()`: `ReturnToHubAfterRunEnd()` → `GameStateManager.Instance.ReturnToLobby()` 직접 호출
- `GameOver()`: `ui.Show(this)` → `ui.Show()` (StageManager 참조 전달 제거)

**이유:** StageManager는 스테이지 내부 흐름(노드 진행, 전투 트리거 등)에 집중하고, 상태 전환은 GameStateManager에 위임합니다.

---

### 4. `GameOverUIController.cs` — StageManager 의존 제거

**변경:**
- `private StageManager stageManager` 필드 삭제
- `Show(StageManager owner)` → `Show()` (매개변수 제거)
- `ReturnToHub()`: `stageManager?.ReturnToHubAfterRunEnd()` → `GameStateManager.Instance.ReturnToLobby()`
- `RestartStage()`: `stageManager?.RestartCurrentRun()` → `GameStateManager.Instance.RestartCurrentRun()`

**이유:** UI 컴포넌트가 도메인 매니저(StageManager)를 알 필요가 없습니다. 상태 전환 요청은 GameStateManager라는 단일 인터페이스를 통해 이루어져야 합니다.

---

### 5. `GameOverUIControllerTests.cs` — 시그니처 반영

**변경:** `controller.Show(null)` → `controller.Show()`

**이유:** `Show()` 메서드의 시그니처 변경을 테스트 코드에 반영합니다. GameStateManager 싱글톤이 테스트 환경에 없으므로 상태 전환 로직은 실행되지 않고, 순수 UI 동작(패널 표시/숨김)만 테스트됩니다.

---

### 6. `DebugConsole.cs` — 로비 복귀 디버그 버튼 추가

**추가:** "로비로 복귀 (전투 정리 + 상태 전환)" 버튼

**이유:** main 브랜치에서 구현된 디버그 기능입니다. 전투 외 상황에서도 강제로 로비로 복귀할 수 있어 개발 중 테스트에 유용합니다. `GameStateManager.ReturnToLobby()`를 직접 호출합니다.

---

## 호출 흐름 요약

```
[게임오버 패널 — 허브 복귀]
GameOverUIController.ReturnToHub()
  → GameStateManager.ReturnToLobby()
    → 각 매니저 정리 → ChangeState(Lobby)

[게임오버 패널 — 재시작]
GameOverUIController.RestartStage()
  → GameStateManager.RestartCurrentRun()
    → 각 매니저 정리 → 런 설정 재적용 → ChangeState(InGame) → InitializeGame()

[런 클리어]
StageRouteManager.OnRunCleared
  → StageManager.HandleRunCleared()
    → GameStateManager.ReturnToLobby()

[디버그 콘솔]
DebugConsole "로비로 복귀" 버튼
  → GameStateManager.ReturnToLobby()
```

---

## 이전 세션에서 적용된 변경 (참고)

- `SaveManager.cs`: `ClearStageProgress()` 메서드 추가 — 세이브 파일 자체를 삭제하지 않고 현재 런의 `StageProgressData`만 초기화
- `StageManager.cs`: `DeleteSaveGame()` → `ClearStageProgress()` 교체 (현재 세션에서 해당 메서드 자체가 GameStateManager로 이동됨)
