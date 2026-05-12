# Inventory Action Deck Runtime Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 인벤토리에서 획득한 행동 인스턴스를 전투덱과 연결하고, 원본 `Action` ScriptableObject를 직접 수정하지 않는 런타임 행동 생성 구조를 만든다.

**Architecture:** 기존 프로젝트에는 이미 `Action -> InventoryAction -> DeckAction -> ActionInstance`에 가까운 흐름이 있다. 큰 리팩토링보다 이 흐름을 살리되, 저장 가능한 ID 기반 인벤토리/덱 데이터를 추가하고, 전투 시작 시 원본 데이터와 인스턴스 강화 정보를 합쳐 런타임 행동을 생성하는 방향으로 확장한다.

**Tech Stack:** Unity, C#, ScriptableObject, Easy Save 3, Unity Editor Tests

---

## 다음 세션 시작 지침

- 이 문서는 설계/인수인계용 문서다. 코드 수정 전 아래 `확인 질문 답변란`을 먼저 확인한다.
- 답변란이 비어 있으면 사용자에게 해당 선택지를 확인받고, 승인 전에는 실제 코드 수정으로 넘어가지 않는다.
- 기존 코드 스타일을 유지한다. 특히 `Singleton<T>`, `Manager` 구조, `ScriptableObject` 데이터 구조는 무리하게 갈아엎지 않는다.
- 원본 `Action` 에셋은 전투 중 직접 수정하지 않는다.
- 저장 데이터에는 가능하면 `Action` 에셋 전체를 넣지 않고, 원본 행동 ID와 인스턴스 변경값만 저장한다.
- 변경 전 반드시 변경 예정 파일과 이유를 사용자에게 보고한다.

## 확인 질문 답변란

다음 항목은 구현 전에 사용자가 답을 남길 수 있도록 비워 둔다.

### 1. 새 행동 획득 시 자동 장착 정책

선택지:

- 빈 슬롯에 자동 장착
- 인벤토리에만 추가
- 기본 덱에는 표시하지만 장착은 수동
- 기타

사용자 답변:

```text

```

### 2. 강화 방식

선택지:

- 레벨 기반 간단 계산
- `valueBonus` / `costBonus` 직접 저장
- `upgradeIds` 기반 옵션 조합
- `ActionUpgradeData` ScriptableObject 테이블
- 기타

사용자 답변:

```text

```

### 3. 행동 중복 보유 허용 여부

선택지:

- 허용: 같은 `actionDataId`라도 서로 다른 `instanceId`와 강화 상태를 가진다.
- 비허용: 같은 행동 획득 시 기존 인스턴스를 강화하거나 보상으로 치환한다.
- 기타

사용자 답변:

```text

```

### 4. 덱 슬롯 수와 타입 분리 방식

선택지:

- 공격 슬롯과 방어 슬롯을 별도로 고정한다.
- 슬롯은 하나의 리스트이고 `Action.type`으로 공격/방어를 자동 분리한다.
- 슬롯 없이 인벤토리 행동 전체를 사용 가능 목록으로 본다.
- 기타

사용자 답변:

```text

```

## 현재 발견한 구조

### 관련 파일

- `Assets/Script/Combat/Actions/Action.cs`
- `Assets/Script/Combat/Actions/ActionEffect.cs`
- `Assets/Script/Combat/Actions/ActionInstance.cs`
- `Assets/Script/Combat/Actions/DeckAction.cs`
- `Assets/Script/Inventory/InventoryAction.cs`
- `Assets/Script/Inventory/InventoryManager.cs`
- `Assets/Script/Units/Unit.cs`
- `Assets/Script/Units/Unit_Player.cs`
- `Assets/Script/Units/UnitData.cs`
- `Assets/Script/Save/SaveData.cs`
- `Assets/Script/Save/SaveManager.cs`
- `Assets/Script/Rewards/RewardData.cs`
- `Assets/Script/Rewards/RewardType.cs`
- `Assets/Script/Stage/StageRewardFlowManager.cs`
- `Assets/Script/Stage/StageShopFlowManager.cs`
- `Assets/Script/Debug/DebugConsole.cs`

### 관련 클래스

- `Action`: 전투 행동의 원본 ScriptableObject. `actionName`, `icon`, `type`, `value`, `cost`, `description`, `effects`를 가진다.
- `ActionEffect`: `Action`에 붙는 효과 ScriptableObject. `ActionInstance`를 받아 `OnEquipped`, `OnExecuted` 타이밍에 효과를 적용한다.
- `InventoryAction`: 현재 인벤토리 행동 인스턴스에 해당한다. `baseAction`, `modifiedValue`, `modifiedCost`를 가진다.
- `InventoryManager`: `List<InventoryAction>`을 보유하고 `AddAction`, `AddModifiedAction`, `InitializeFromLoad` 등을 제공한다.
- `DeckAction`: 전투 중 덱 버튼에 표시되는 행동 데이터. `baseAction`, `parentInventoryAction`, `currentCombatValue`, `currentCombatCost`를 가진다.
- `ActionInstance`: 실제 선택되어 실행될 예정 행동. `currentValue`, `currentCost`, `sourceDeckAction`을 가진다.
- `Unit`: `attackActions`, `defenseActions`, `plannedAttackActions`, `plannedDefenseActions`를 보유하고 전투 행동 선택/해제를 처리한다.
- `Unit_Player`: 인벤토리에 행동이 있으면 플레이어의 전투덱을 인벤토리 기반 `DeckAction`으로 덮어쓴다.
- `SaveData.InventorySaveData`: 현재 `List<InventoryAction>`을 직접 저장한다.
- `RewardData` / `RewardType`: 보상 타입과 수치를 ScriptableObject로 정의한다.
- `StageRewardFlowManager`: 보상 선택과 보상 적용을 처리한다.
- `StageShopFlowManager`: 상점 구매 후 `RewardData`를 적용한다.

### 현재 데이터 흐름

1. 기본 유닛 데이터는 `UnitData.attackActions`, `UnitData.defenseActions`에 원본 `Action` 에셋을 직접 가진다.
2. `Unit.Init(UnitData data)`가 원본 `Action`을 `DeckAction`으로 복사해서 `attackActions`, `defenseActions`를 구성한다.
3. `Unit_Player.Init(UnitData data)`는 `InventoryManager.Instance.InventoryActions`가 있으면 기존 덱을 비우고, 인벤토리의 `InventoryAction`을 `DeckAction`으로 변환해 플레이어 덱에 넣는다.
4. `BattleUIManager.GenerateDeckUI()`는 `Unit.attackActions` 또는 `Unit.defenseActions`를 버튼으로 표시한다.
5. `DeckActionButton` 클릭 시 `Unit.EquipAction(DeckAction action)`이 호출된다.
6. `Unit.EquipAction()`은 `DeckAction`에서 `ActionInstance`를 만들고 `plannedAttackActions` 또는 `plannedDefenseActions`에 넣는다.
7. `BattleManager.ExecuteTurnLogic()`은 `ActionInstance.currentValue`와 `ActionInstance.currentCost`로 피로도 차감, 공격/방어 계산, 데미지 적용을 수행한다.
8. `SaveManager.SaveGame()`은 `InventoryManager.InventoryActions`를 `SaveData.InventorySaveData.inventoryActions`에 그대로 저장한다.
9. `GameInitializer.InitializeGame()`은 로드 시 `InventoryManager.InitializeFromLoad()`로 인벤토리를 복원한다.

### 문제점/부족한 점

- `InventoryAction`이 저장 데이터와 런타임 데이터를 겸하고 있다.
- `InventoryAction`이 `Action` ScriptableObject 참조를 직접 저장한다.
- `InventoryAction`에 안정적인 `instanceId`, `actionDataId`, `level`, `upgradeIds`, `acquiredAtStage`, `isNew`가 없다.
- 전투덱 장착 저장 구조가 없다.
- 현재 전투덱은 인벤토리 전체를 타입별로 모두 보여주는 구조에 가깝다.
- `DeckAction.parentInventoryAction`은 객체 참조라 저장/로드용 연결 키로 적합하지 않다.
- `GameInitializer`는 아군을 먼저 스폰한 뒤 인벤토리를 로드한다. 로드된 인벤토리가 이미 스폰된 플레이어 덱에 반영되지 않을 수 있다.
- 보상 시스템에는 아직 행동 획득용 `RewardType`이 없다.

## 추천 구조

### 원본 행동 데이터

기존 `Action : ScriptableObject`를 원본 행동 데이터로 유지한다.

추천 최소 추가 필드:

```csharp
public string actionId;
```

역할:

- 저장 데이터가 원본 행동을 찾기 위한 안정 ID.
- 에셋 이름 변경이나 참조 깨짐에 대비한다.
- 전투 중에는 `Action.value`, `Action.cost`, `Action.effects`를 직접 수정하지 않는다.

### 인벤토리 행동 인스턴스

기존 `InventoryAction`을 확장하거나 저장 DTO와 런타임 객체를 분리한다.

최소 침습 추천:

- 기존 `InventoryAction`은 런타임 인벤토리 객체로 유지한다.
- 저장 전용 `InventoryActionSaveData`를 새로 둔다.
- `InventoryAction`에는 `instanceId`, `actionDataId`, `level`, `upgradeIds`, `acquiredAtStage`, `isNew`를 추가한다.
- `baseAction`은 런타임 복원 후 참조용으로만 사용한다.

권장 필드:

```csharp
[Serializable]
public class InventoryAction
{
    public string instanceId;
    public string actionDataId;
    public Action baseAction;
    public int level = 1;
    public List<string> upgradeIds = new List<string>();
    public int acquiredAtStage;
    public bool isNew = true;

    public int modifiedValue;
    public int modifiedCost;
}
```

### 전투덱 장착 데이터

새 저장 구조 `PlayerDeckSaveData`를 추가한다.

핵심 원칙:

- 덱 슬롯은 원본 `Action`을 참조하지 않는다.
- 덱 슬롯은 `InventoryAction.instanceId`만 참조한다.
- 전투 시작 또는 플레이어 스폰 시 `DeckSaveData + InventoryAction + Action`을 합쳐 `DeckAction`을 만든다.

예시:

```csharp
[Serializable]
public class PlayerDeckSaveData
{
    public List<EquippedActionSlotSaveData> equippedSlots = new List<EquippedActionSlotSaveData>();
}

[Serializable]
public class EquippedActionSlotSaveData
{
    public int deckSlotIndex;
    public string equippedInventoryActionInstanceId;
}
```

### 전투용 RuntimeAction

현재 프로젝트에서는 `DeckAction`과 `ActionInstance`가 이미 런타임 역할을 한다.

추천:

- 새 `RuntimeAction` 클래스를 바로 만들기보다 기존 `DeckAction`과 `ActionInstance`를 살린다.
- `DeckAction`은 전투 시작 시 덱 목록에 올라가는 런타임 행동.
- `ActionInstance`는 플레이어가 이번 턴에 선택한 실제 실행 예정 행동.
- 필요하면 이후 `DeckAction` 이름을 `RuntimeDeckAction`으로 바꾸는 리팩토링을 별도 작업으로 분리한다.

### 강화 계산 방식

현재 구조에는 “레벨 기반 + 계산기 클래스”가 가장 자연스럽다.

추천 최소 구조:

```csharp
public static class ActionUpgradeCalculator
{
    public static int CalculateValue(Action baseAction, InventoryAction inventoryAction)
    {
        return baseAction.value + GetValueBonus(inventoryAction);
    }

    public static int CalculateCost(Action baseAction, InventoryAction inventoryAction)
    {
        return baseAction.cost + GetCostBonus(inventoryAction);
    }
}
```

예시 규칙:

- `level = 1`: 원본 그대로
- `level = 2`: `value + 10`, `cost + 5`
- 이후 `upgradeIds` 또는 `ActionUpgradeData`가 필요해지면 계산기 안에서 확장한다.

### 저장/로드 방식

현재 프로젝트는 Easy Save 3를 사용하므로 `SaveData` 안에 `[Serializable]` DTO를 추가하는 방식이 자연스럽다.

저장 데이터는 다음처럼 구성한다.

```csharp
[Serializable]
public class StageProgressSaveData
{
    public StageSaveData StageData = new StageSaveData();
    public InventorySaveData InventoryData = new InventorySaveData();
    public PlayerDeckSaveData DeckData = new PlayerDeckSaveData();
    public MapSaveData MapData = new MapSaveData();
    public EconomySaveData EconomyData = new EconomySaveData();
    public ShopSaveData ShopData = new ShopSaveData();
}
```

```csharp
[Serializable]
public class InventorySaveData
{
    public List<InventoryActionSaveData> inventoryActions = new List<InventoryActionSaveData>();
}

[Serializable]
public class InventoryActionSaveData
{
    public string instanceId;
    public string actionDataId;
    public int level = 1;
    public List<string> upgradeIds = new List<string>();
    public int acquiredAtStage;
    public bool isNew;
}
```

로드 시에는 `actionDataId`를 사용해 원본 `Action`을 다시 찾아 `InventoryAction` 런타임 객체를 만든다.

## 데이터 흐름

1. 보상 또는 상점 구매로 새로운 행동을 얻는다.
2. `InventoryManager`가 원본 `Action`을 받아 `InventoryAction`을 생성한다.
3. `InventoryAction`은 고유 `instanceId`와 원본 `actionDataId`를 가진다.
4. 자동 장착 정책에 따라 빈 덱 슬롯에 `instanceId`를 넣거나, 인벤토리에만 보관한다.
5. 저장 시 `InventoryActionSaveData`와 `PlayerDeckSaveData`를 ES3에 저장한다.
6. 로드 시 `ActionDatabase`가 `actionDataId`로 원본 `Action`을 찾는다.
7. `InventoryManager`가 저장 DTO를 런타임 `InventoryAction`으로 복원한다.
8. 플레이어 전투 시작 또는 스폰 시 덱 슬롯의 `equippedInventoryActionInstanceId`를 따라 인벤토리 행동을 찾는다.
9. 원본 `Action + InventoryAction 강화 정보`를 계산해 `DeckAction`을 만든다.
10. 전투 중 선택한 `DeckAction`은 `ActionInstance`가 된다.
11. 실제 전투 로직은 `ActionInstance.currentValue/currentCost`만 사용한다.

## 저장 데이터 예시

```json
{
  "StageProgressData": {
    "InventoryData": {
      "inventoryActions": [
        {
          "instanceId": "act-inst-0001",
          "actionDataId": "attack_basic",
          "level": 2,
          "upgradeIds": ["damage_up_01"],
          "acquiredAtStage": 1,
          "isNew": false
        },
        {
          "instanceId": "act-inst-0002",
          "actionDataId": "defend_basic",
          "level": 1,
          "upgradeIds": [],
          "acquiredAtStage": 1,
          "isNew": true
        }
      ]
    },
    "DeckData": {
      "equippedSlots": [
        {
          "deckSlotIndex": 0,
          "equippedInventoryActionInstanceId": "act-inst-0001"
        },
        {
          "deckSlotIndex": 1,
          "equippedInventoryActionInstanceId": "act-inst-0002"
        }
      ]
    }
  }
}
```

## 구현 전 변경 예정 파일 후보

아래는 실제 구현 전에 사용자에게 보고할 후보 목록이다. 승인 후 확정한다.

### 새로 추가 가능성이 높은 파일

- `Assets/Script/Combat/Actions/ActionDatabase.cs`
  - `actionDataId`로 원본 `Action`을 찾는 레지스트리 역할.
- `Assets/Script/Combat/Actions/ActionUpgradeCalculator.cs`
  - 원본 `Action`과 `InventoryAction`을 합쳐 최종 value/cost를 계산.
- `Assets/Script/Combat/Actions/ActionRuntimeFactory.cs`
  - `InventoryAction`에서 `DeckAction`을 생성하는 책임.
- `Assets/Script/Deck/PlayerDeckManager.cs`
  - 장착 슬롯과 `instanceId` 연결을 관리.

### 수정 가능성이 높은 파일

- `Assets/Script/Combat/Actions/Action.cs`
  - `actionId` 추가.
- `Assets/Script/Inventory/InventoryAction.cs`
  - `instanceId`, `actionDataId`, `level`, `upgradeIds`, `acquiredAtStage`, `isNew` 추가.
- `Assets/Script/Inventory/InventoryManager.cs`
  - 저장 DTO export/import, `instanceId` 조회, 행동 획득 메서드 정리.
- `Assets/Script/Combat/Actions/DeckAction.cs`
  - `parentInventoryAction` 직접 참조 대신 `parentInventoryActionInstanceId`를 추가하거나 병행.
- `Assets/Script/Units/Unit_Player.cs`
  - 인벤토리 전체를 덱으로 복사하는 로직을 장착 슬롯 기반으로 변경.
- `Assets/Script/Save/SaveData.cs`
  - `InventoryActionSaveData`, `PlayerDeckSaveData`, `EquippedActionSlotSaveData` 추가.
- `Assets/Script/Save/SaveManager.cs`
  - 인벤토리/덱 저장 방식 변경.
- `Assets/Script/Core/GameInitializer.cs`
  - 로드 순서 조정. 인벤토리와 덱 데이터를 복원한 뒤 플레이어 덱이 구성되도록 한다.
- `Assets/Script/Rewards/RewardType.cs`
  - 행동 획득용 타입 추가. 예: `AddAction`.
- `Assets/Script/Rewards/RewardData.cs`
  - 보상으로 줄 `Action` 또는 `actionDataId` 필드 추가.
- `Assets/Script/Stage/StageRewardFlowManager.cs`
  - `RewardType.AddAction` 적용 로직 추가.
- `Assets/Script/Stage/StageShopFlowManager.cs`
  - 상점 구매 흐름은 `RewardData` 적용을 재사용하므로 보통 큰 변경은 필요 없다.

## 구현 단계 제안

### Phase 1. 기존 구조 재확인

- [ ] 현재 브랜치의 최신 코드에서 관련 파일이 위 조사 내용과 같은지 확인한다.
- [ ] `rg -n "InventoryAction|DeckAction|ActionInstance|RewardType|InventorySaveData|SaveGame" Assets/Script Assets/Tests -g "*.cs"`로 참조 위치를 다시 확인한다.
- [ ] 코드 수정 전 사용자에게 변경 예정 파일과 이유를 보고한다.

### Phase 2. 최소 데이터 모델 설계

- [ ] `Action`에 안정 ID 필드를 추가할지, 별도 데이터베이스에서 에셋 이름을 ID로 사용할지 결정한다.
- [ ] `InventoryAction`을 저장 DTO와 분리할지, 기존 클래스를 확장할지 결정한다.
- [ ] `PlayerDeckSaveData`를 `SaveData.StageProgressSaveData`에 추가한다.
- [ ] 저장 데이터가 원본 `Action` 전체를 저장하지 않도록 export/import 메서드 경계를 잡는다.

### Phase 3. 저장/로드 구조 추가

- [ ] `InventoryActionSaveData`를 추가한다.
- [ ] `InventoryManager.ExportSaveData()` 형태의 저장 변환 메서드를 추가한다.
- [ ] `InventoryManager.InitializeFromLoad(InventorySaveData saveData, ActionDatabase database)` 형태의 로드 변환 메서드를 추가한다.
- [ ] `SaveManager.SaveGame()`에서 `List<InventoryAction>` 직접 저장을 DTO 저장으로 바꾼다.
- [ ] 기존 세이브 호환이 필요하면 레거시 `List<InventoryAction>` 로드 경로를 임시로 유지한다.

### Phase 4. 인벤토리와 덱 연결

- [ ] `PlayerDeckManager` 또는 `InventoryManager` 내부에 덱 슬롯 데이터를 둘 위치를 결정한다.
- [ ] 슬롯에는 `equippedInventoryActionInstanceId`만 저장한다.
- [ ] 새 행동 획득 시 확인 질문 답변에 따른 자동 장착 정책을 적용한다.
- [ ] 중복 보유 정책에 따라 `AddAction` 동작을 확정한다.

### Phase 5. RuntimeAction 생성기 추가

- [ ] `ActionUpgradeCalculator`를 추가한다.
- [ ] `ActionRuntimeFactory` 또는 `DeckAction` 생성 메서드를 추가한다.
- [ ] `DeckAction` 생성 시 원본 `Action.value/cost`와 `InventoryAction.level/upgradeIds`로 `currentCombatValue/currentCombatCost`를 계산한다.
- [ ] 원본 `Action` 값을 직접 수정하지 않는지 확인한다.

### Phase 6. 기존 전투 로직과 연결

- [ ] `Unit_Player.Init()`에서 인벤토리 전체를 덱으로 복사하는 로직을 장착 슬롯 기반으로 바꾼다.
- [ ] `BattleUIManager.GenerateDeckUI()`는 기존처럼 `Unit.attackActions`와 `Unit.defenseActions`를 사용하게 두어 UI 변경을 최소화한다.
- [ ] `Unit.EquipAction()`과 `ActionInstance` 생성 흐름은 가능하면 그대로 유지한다.
- [ ] `BattleManager.ExecuteTurnLogic()`은 `ActionInstance.currentValue/currentCost`를 계속 사용하게 둔다.

### Phase 7. 보상/상점 연결

- [ ] `RewardType`에 행동 획득 타입을 추가한다.
- [ ] `RewardData`에 지급할 행동 ID 또는 `Action` 참조를 추가한다.
- [ ] `StageRewardFlowManager.ApplyReward()`에서 행동 보상을 `InventoryManager.AddAction()`으로 연결한다.
- [ ] 상점은 `ShopOfferData.Reward`를 통해 같은 보상 적용 로직을 타므로, 별도 구매 로직 변경은 최소화한다.

### Phase 8. 테스트 및 검증

- [ ] 인벤토리에 새 행동 추가 시 `instanceId`가 생성되는지 확인한다.
- [ ] 같은 원본 행동을 여러 번 획득할 때 정책대로 동작하는지 확인한다.
- [ ] 저장 후 로드했을 때 `actionDataId`로 원본 `Action`이 복원되는지 확인한다.
- [ ] 덱 슬롯이 `InventoryAction.instanceId`를 통해 복원되는지 확인한다.
- [ ] 강화된 행동의 `DeckAction.currentCombatValue/currentCombatCost`가 기대값으로 계산되는지 확인한다.
- [ ] 전투 실행 후 원본 `Action.value/cost`가 변하지 않는지 확인한다.
- [ ] 기존 보상/상점/전투 테스트가 깨지지 않는지 확인한다.

## 추천 기본 선택

사용자가 별도 답을 주지 않으면 다음 선택이 현재 코드에 가장 덜 침습적이다.

- 자동 장착: 빈 슬롯이 있으면 자동 장착, 없으면 인벤토리에만 추가.
- 강화 방식: `level` 기반 간단 계산으로 시작.
- 중복 보유: 허용. 같은 `actionDataId`라도 서로 다른 `instanceId`를 가진다.
- 덱 슬롯: 공격/방어를 별도 슬롯으로 둘지 여부는 UI 요구가 없으면 `Action.type`으로 자동 분리한다.

## 다음 세션에서 첫 응답으로 해야 할 일

1. 이 문서를 읽었다고 사용자에게 짧게 알린다.
2. `확인 질문 답변란`이 채워져 있는지 확인한다.
3. 답변이 비어 있으면 구현하지 말고 선택지를 확인한다.
4. 답변이 채워져 있으면 `변경 예정 파일과 이유`를 먼저 보고한다.
5. 사용자 승인 후 구현을 시작한다.

