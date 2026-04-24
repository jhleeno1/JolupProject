# Stage Hub and Game Over Flow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the main flow Title -> Hub -> selected `StageRunConfiguration` -> InGame, and make defeat show a game-over UI with "Return to Hub" and "Restart Same Stage" actions.

**Architecture:** Keep `StageRouteManager.BuildStageRun()` as the internal route builder. Make the hub responsible for choosing a `StageRunConfiguration`, and make game-over cleanup a small coordinated flow around `StageManager`, `BattleManager`, `GameStateManager`, and `GameInitializer`.

**Tech Stack:** Unity 6000, C#, UGUI `Canvas` / `Button`, ScriptableObject `StageRunConfiguration`, existing singleton managers.

---

## Current Project Findings

- A basic hub already exists.
- `Assets/Script/UI/LobbyUIController.cs` has two hard-coded map configs: `mapConfig_Chapter1` and `mapConfig_Tutorial`.
- `Assets/Script/UI/TitleUIController.cs` already transitions Title -> Lobby.
- `Assets/Script/Core/GameStateManager.cs` already has `Title`, `Lobby`, `InGame` states and scene root switching.
- `Assets/Scenes/SampleScene.unity` already wires `stateRoot_Lobby` to `[Parent] Lobby Root` and contains `[Canvas] Temp Lobby`.
- Existing stage configs are temporary assets:
  - `Assets/Temp/Run1.asset`: mostly empty, falls back to runtime defaults, default final stage 9.
  - `Assets/Temp/Run2.asset`: tutorial-like run, `finalStageNumber: 2`, final boss node points to `BattleStageNode.asset`.
- `StageRouteManager.stageRunConfiguration` is null in the scene, so runtime selection via hub is already the expected path.

## Main Gaps

- Hub is prototype-level and not data-driven. Adding a stage requires new serialized fields and buttons.
- Hub stage list is not a `List<StageRunConfiguration>`.
- Stage config assets live under `Assets/Temp`, which makes them look disposable.
- Defeat currently only calls `StageManager.GameOver()`, and `GameOver()` only writes debug text.
- There is no game-over UI panel.
- There is no public full battle cleanup. `GameInitializer.InitializeGame()` always spawns a new ally, so restart can duplicate allies unless battle state is cleared first.
- Final route clear currently logs `All stages cleared. Route End!` and stops; it does not return to hub.

## Recommended Approach

Use a conservative incremental approach:

1. Add cleanup APIs first.
2. Add game-over UI and wire it to `StageManager.GameOver()`.
3. Refactor hub to use a list of stage entries.
4. Route both game-over and full-clear exits back through the same cleanup-to-hub flow.

This avoids a broad manager rewrite and fits the existing split where `StageManager` coordinates nodes, `StageRouteManager` owns route progression, and `GameStateManager` owns top-level screen state.

## File Map

- Modify `Assets/Script/Combat/BattleManager.cs`
  - Add public cleanup methods for coroutines, enemies, allies, and transient turn state.
- Modify `Assets/Script/Stage/StageRouteManager.cs`
  - Track the selected/current `StageRunConfiguration`.
  - Add route reset/stop helper.
  - Expose route-clear event or callback.
- Modify `Assets/Script/Stage/StageManager.cs`
  - Make `GameOver()` open game-over UI instead of only debug text.
  - Add methods for game-over button actions.
  - Add shared cleanup-to-hub method.
- Modify `Assets/Script/Core/GameInitializer.cs`
  - Ensure new run starts from a clean battle field.
  - Optionally accept a selected config directly, or keep selection through `StageRouteManager.SetRunConfiguration()`.
- Modify `Assets/Script/UI/LobbyUIController.cs`
  - Replace hard-coded map fields with `List<StageRunConfiguration>`.
  - Generate or bind stage buttons from the list.
- Create `Assets/Script/UI/GameOverUIController.cs`
  - Own the game-over panel and two button callbacks.
- Scene work in `Assets/Scenes/SampleScene.unity`
  - Add game-over `Canvas`/panel under an appropriate UI root.
  - Assign buttons to `GameOverUIController`.
  - Assign `GameOverUIController` reference to `StageManager` or let `StageManager` find it.
- Asset organization
  - Move or recreate `Run1.asset`, `Run2.asset`, and future configs under `Assets/ScriptableData/Stage/Runs/`.

---

## Task 1: Add Battle Cleanup API

**Files:**
- Modify: `Assets/Script/Combat/BattleManager.cs`

- [ ] Add a method that stops battle coroutines and resets input/turn flags.

```csharp
public void StopBattleLoop()
{
    StopAllCoroutines();
    currentTurnState = TurnState.None;
    isPlayerActionConfirmed = false;
    OnPlayerActionCompleted?.Invoke();
}
```

- [ ] Add a method that clears enemies safely.

```csharp
public void ClearEnemies()
{
    foreach (Unit enemy in field.enemies)
    {
        if (enemy == null) continue;
        enemy.OnDied -= HandleUnitDied;
        if (enemy.gameObject != null)
            Destroy(enemy.gameObject);
    }

    field.enemies.Clear();
}
```

- [ ] Add a method that clears allies safely.

```csharp
public void ClearAllies()
{
    foreach (Unit ally in field.allies)
    {
        if (ally == null) continue;
        ally.OnDied -= HandleUnitDied;
        if (ally.gameObject != null)
            Destroy(ally.gameObject);
    }

    field.allies.Clear();
}
```

- [ ] Add a single run cleanup method used by hub return and restart.

```csharp
public void ClearBattleField(bool clearAllies)
{
    StopBattleLoop();
    ClearEnemies();
    awardedGoldUnitIds.Clear();

    if (clearAllies)
        ClearAllies();
}
```

- [ ] Update `ChangeEnemy()` to call `ClearEnemies()` instead of duplicating enemy cleanup logic.

- [ ] Verify in Unity compile that private access remains valid because new methods live inside `BattleManager`.

Expected result: repeated calls to new game/restart do not duplicate allies or keep old enemies/coroutines.

---

## Task 2: Add Game Over UI Controller

**Files:**
- Create: `Assets/Script/UI/GameOverUIController.cs`
- Modify: `Assets/Script/Stage/StageManager.cs`
- Scene: `Assets/Scenes/SampleScene.unity`

- [ ] Create `GameOverUIController`.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class GameOverUIController : MonoBehaviour
{
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button button_ReturnToHub;
    [SerializeField] private Button button_RestartStage;

    private StageManager stageManager;

    private void Awake()
    {
        Hide();
    }

    private void OnEnable()
    {
        if (button_ReturnToHub != null)
            button_ReturnToHub.onClick.AddListener(ReturnToHub);
        if (button_RestartStage != null)
            button_RestartStage.onClick.AddListener(RestartStage);
    }

    private void OnDisable()
    {
        if (button_ReturnToHub != null)
            button_ReturnToHub.onClick.RemoveListener(ReturnToHub);
        if (button_RestartStage != null)
            button_RestartStage.onClick.RemoveListener(RestartStage);
    }

    public void Show(StageManager owner)
    {
        stageManager = owner;
        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void ReturnToHub()
    {
        Hide();
        stageManager?.ReturnToHubAfterRunEnd();
    }

    private void RestartStage()
    {
        Hide();
        stageManager?.RestartCurrentRun();
    }
}
```

- [ ] Add a serialized field to `StageManager`.

```csharp
[Header("Game Over UI")]
[SerializeField] private GameOverUIController gameOverUIController;
```

- [ ] Update `StageManager.GameOver()`.

```csharp
public void GameOver()
{
    UpdateDebugText("Player Dead. Game Over!");

    if (BattleManager.Instance != null)
        BattleManager.Instance.StopBattleLoop();

    GameOverUIController ui = gameOverUIController != null
        ? gameOverUIController
        : FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);

    if (ui != null)
        ui.Show(this);
    else
        Debug.LogWarning("[StageManager] GameOverUIController was not found.");
}
```

- [ ] Add two public methods to `StageManager`.

```csharp
public void ReturnToHubAfterRunEnd()
{
    CleanupRunForHubReturn();

    if (GameStateManager.Instance != null)
        GameStateManager.Instance.ChangeState(GameState.Lobby);
}

public void RestartCurrentRun()
{
    CleanupRunForRestart();

    if (GameStateManager.Instance != null)
        GameStateManager.Instance.ChangeState(GameState.InGame);

    GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
    if (initializer != null)
        initializer.InitializeGame(loadFromSave: false);
    else
        Debug.LogWarning("[StageManager] GameInitializer was not found for restart.");
}
```

- [ ] Add private cleanup helpers.

```csharp
private void CleanupRunForHubReturn()
{
    StopAllCoroutines();
    currentNodeData = null;
    nodeCompletionScheduled = false;

    if (BattleManager.Instance != null)
        BattleManager.Instance.ClearBattleField(clearAllies: true);

    if (InventoryManager.Instance != null)
        InventoryManager.Instance.InitializeNewInventory();

    if (RunEconomyManager.Instance != null)
        RunEconomyManager.Instance.ResetRun();

    if (RunShopStateRepository.Instance != null)
        RunShopStateRepository.Instance.ResetRun();
}

private void CleanupRunForRestart()
{
    CleanupRunForHubReturn();
}
```

- [ ] In the scene, create a disabled game-over panel with:
  - Title text: `Game Over`
  - Button: `허브로 복귀`
  - Button: `같은 스테이지 재시작`
  - `GameOverUIController.panelRoot` assigned to the panel object.

Expected result: on defeat, combat stops and the game-over panel is visible.

---

## Task 3: Make Hub Stage List Data-Driven

**Files:**
- Modify: `Assets/Script/UI/LobbyUIController.cs`
- Optional create: `Assets/Script/UI/StageSelectionButtonUI.cs`
- Scene: `Assets/Scenes/SampleScene.unity`

- [ ] Replace the two hard-coded config fields with a list.

```csharp
[Header("Stage Run Configurations")]
[SerializeField] private List<StageRunConfiguration> stageRunConfigurations = new List<StageRunConfiguration>();
```

- [ ] If keeping existing fixed buttons temporarily, bind the first two entries to current buttons for a safe migration.

```csharp
private void OnChapter1Selected()
{
    StartMap(stageRunConfigurations.Count > 0 ? stageRunConfigurations[0] : null);
}

private void OnTutorialSelected()
{
    StartMap(stageRunConfigurations.Count > 1 ? stageRunConfigurations[1] : null);
}
```

- [ ] Preferred final version: use a button prefab and generate buttons.

```csharp
[SerializeField] private Transform stageButtonContainer;
[SerializeField] private Button stageButtonPrefab;

private readonly List<Button> generatedButtons = new List<Button>();

private void BuildStageButtons()
{
    ClearGeneratedButtons();

    foreach (StageRunConfiguration config in stageRunConfigurations)
    {
        if (config == null || stageButtonPrefab == null || stageButtonContainer == null)
            continue;

        Button button = Instantiate(stageButtonPrefab, stageButtonContainer);
        generatedButtons.Add(button);

        TMPro.TMP_Text label = button.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null)
            label.text = config.name;

        StageRunConfiguration capturedConfig = config;
        button.onClick.AddListener(() => StartMap(capturedConfig));
    }
}

private void ClearGeneratedButtons()
{
    foreach (Button button in generatedButtons)
    {
        if (button == null) continue;
        button.onClick.RemoveAllListeners();
        Destroy(button.gameObject);
    }

    generatedButtons.Clear();
}
```

- [ ] In `OnEnable()`, call `BuildStageButtons()` before `RefreshContinueButton()`.

- [ ] In `OnDisable()`, call `ClearGeneratedButtons()`.

- [ ] Keep Continue behavior separate from stage selection.

Expected result: hub can display any number of `StageRunConfiguration` assets from a serialized list.

---

## Task 4: Preserve Selected Stage for Restart

**Files:**
- Modify: `Assets/Script/Stage/StageRouteManager.cs`
- Modify: `Assets/Script/Stage/StageManager.cs`

- [ ] Add a public getter to `StageRouteManager`.

```csharp
public StageRunConfiguration CurrentRunConfiguration => stageRunConfiguration;
```

- [ ] In `StageManager.RestartCurrentRun()`, rely on the existing selected config still stored in `StageRouteManager`.

```csharp
StageRunConfiguration currentConfig = StageRouteManager.Instance != null
    ? StageRouteManager.Instance.CurrentRunConfiguration
    : null;

if (StageRouteManager.Instance != null && currentConfig != null)
    StageRouteManager.Instance.SetRunConfiguration(currentConfig);
```

- [ ] Decide exact restart semantics:
  - Recommended: "same stage" means same `StageRunConfiguration`, restart from stage 1 of that run.
  - Avoid rebuilding at the defeated stage unless the game design explicitly wants checkpoint-style retries.

Expected result: the restart button starts a clean run using the same selected stage/run configuration.

---

## Task 5: Return To Hub On Full Clear

**Files:**
- Modify: `Assets/Script/Stage/StageRouteManager.cs`
- Modify: `Assets/Script/Stage/StageManager.cs`

- [ ] Add an event to `StageRouteManager`.

```csharp
public event System.Action OnRunCleared;
```

- [ ] Fire it when route is complete.

```csharp
if (nextStage > EffectiveFinalStageNumber)
{
    Debug.Log("[StageRouteManager] All stages cleared. Route End!");
    OnRunCleared?.Invoke();
    yield break;
}
```

- [ ] Subscribe in `StageManager.OnEnable()` and unsubscribe in `OnDisable()`.

```csharp
private void OnEnable()
{
    if (StageRouteManager.Instance != null)
        StageRouteManager.Instance.OnRunCleared += HandleRunCleared;
}

private void OnDisable()
{
    if (StageRouteManager.Instance != null)
        StageRouteManager.Instance.OnRunCleared -= HandleRunCleared;
}

private void HandleRunCleared()
{
    ReturnToHubAfterRunEnd();
}
```

- [ ] If singleton initialization order makes `OnEnable()` unreliable, subscribe lazily in `Start()` or inside `ExecuteNode()` once.

Expected result: after final boss clear, the run cleans up and returns to hub.

---

## Task 6: Clean New Run Initialization

**Files:**
- Modify: `Assets/Script/Core/GameInitializer.cs`

- [ ] Before spawning the ally, clear old battle objects when this is a fresh new run.

```csharp
if (!loadFromSave && BattleManager.Instance != null)
{
    BattleManager.Instance.ClearBattleField(clearAllies: true);
}
```

- [ ] Keep load-from-save behavior conservative. If save/load currently expects a new ally spawn, do not change load behavior until save restoration is audited.

- [ ] Consider deleting failed-run save on game over or hub return.

```csharp
if (SaveManager.Instance != null)
    SaveManager.Instance.DeleteSaveGame();
```

Recommended policy: delete the run save only when the player confirms game over action, not when the panel first appears.

Expected result: new run and restart do not duplicate units or keep stale battle state.

---

## Task 7: Move Stage Run Config Assets Out Of Temp

**Files:**
- Create folder: `Assets/ScriptableData/Stage/Runs/`
- Move or recreate:
  - `Assets/Temp/Run1.asset`
  - `Assets/Temp/Run2.asset`

- [ ] Create permanent assets:
  - `Chapter1Run.asset`
  - `TutorialRun.asset`

- [ ] Assign these assets to `LobbyUIController.stageRunConfigurations`.

- [ ] Keep `StageRouteManager.BuildStageRun()` unchanged.

Expected result: the hub presents permanent stage entries and no longer depends on `Assets/Temp`.

---

## Verification Plan

- [ ] Compile in Unity.
  - Expected: no C# compile errors.

- [ ] Manual flow: Title -> Hub.
  - Press title start button.
  - Expected: `GameStateManager.CurrentState == Lobby`, lobby root active, in-game root inactive.

- [ ] Manual flow: Hub -> Chapter 1.
  - Press Chapter 1 generated button.
  - Expected: `StageRouteManager.CurrentRunConfiguration` is Chapter 1 config.
  - Expected: state changes to `InGame`.
  - Expected: one ally and one enemy exist.

- [ ] Manual flow: Hub -> Tutorial.
  - Press Tutorial generated button.
  - Expected: tutorial config is selected.
  - Expected: route final stage is 2 if using current `Run2` behavior.

- [ ] Defeat flow.
  - Force ally death through debug tools or test setup.
  - Expected: `GameOverUIController` panel appears.
  - Expected: battle loop is stopped.

- [ ] Game over -> Hub.
  - Press `허브로 복귀`.
  - Expected: state changes to `Lobby`.
  - Expected: enemies are cleared.
  - Expected: allies are cleared.
  - Expected: economy/shop/inventory run state is reset.

- [ ] Game over -> Restart.
  - Press `같은 스테이지 재시작`.
  - Expected: state changes to `InGame`.
  - Expected: selected run configuration is reused.
  - Expected: no duplicate allies remain.

- [ ] Full clear flow.
  - Clear final boss route.
  - Expected: route clear event fires.
  - Expected: run cleanup happens.
  - Expected: state returns to `Lobby`.

## Risks And Notes

- Existing scripts have Korean comments that appear mojibaked in some terminal output, but source files contain readable Korean in ripgrep results. Preserve file encoding when editing.
- `BattleManager.StopAllCoroutines()` is already used by `ChangeEnemy()`, so a public cleanup wrapper is consistent with existing behavior.
- `GameInitializer.InitializeGame()` currently always spawns an ally. This must be handled before restart work; otherwise restart bugs will look like combat balance bugs.
- If save/load should support continuing the selected configuration, `SaveData` may need to store which `StageRunConfiguration` was selected. Current load restores stage number and seed but does not restore the selected config identity.
- Avoid refactoring `StageManager` broadly during this feature. A prior design note already proposes splitting it, but this task only needs small coordinator methods and UI hooks.
