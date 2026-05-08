# Stage Route Provider DAG 3-Phase Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (recommended) or `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the current `currentStage + 1` stage progression with a provider-based route system, then add DAG map progression, save/load support, and special route providers.

**Architecture:** `StageRouteManager` becomes a facade that delegates progression rules to `IStageRouteProvider`. Stage execution remains in `StageManager`; route state, selectable nodes, completion, save/restore, and run completion are owned by providers. Existing linear gameplay must remain working after Phase 1, DAG gameplay becomes playable after Phase 2, and the original design document is fully implemented after Phase 3.

**Tech Stack:** Unity C#, ScriptableObject data, MonoBehaviour singletons, Easy Save 3, Unity Test Framework Editor tests.

---

## Current Project Facts

The current project already has these relevant files:

- `Assets/Script/Stage/StageRouteManager.cs`: currently builds a linear route, stores `currentStage`, calls `StageManager.ExecuteNode()`, and advances with `currentStage + 1`.
- `Assets/Script/Stage/StageManager.cs`: currently marks nodes completed and calls `StageRouteManager.MoveToNextNode()`.
- `Assets/Script/Stage/StageRunConfiguration.cs`: currently stores only `finalStageNumber`, `startNode`, `finalBossNode`, and `middleNodeTable`.
- `Assets/Script/Stage/Nodes/StageNodeRuntimeData.cs`: currently identifies nodes by `StageNumber`, with no `nodeUid`, DAG depth/lane, parent/child links, or tags.
- `Assets/Script/Save/SaveData.cs` and `Assets/Script/Save/SaveManager.cs`: currently save `currentStage`, `generatedSeed`, and `generatedNodes`.
- `Assets/Script/Map/MapManager.cs`: currently changes map background by stage number; it is not a DAG node-selection UI.

## Global Rules For All Phases

- Preserve existing linear run behavior until DAG mode is explicitly selected.
- Do not remove `StageNumber` in this plan. Keep it as a legacy display/difficulty/reward index while adding `nodeUid` for real route identity.
- Do not put DAG-specific branching logic in `StageManager`.
- Do not make `StageRouteManager` calculate DAG edges or tutorial/boss-rush rules.
- Every phase must compile before moving to the next phase.
- Every phase must include a Unity Editor checklist at the end.

---

# Phase 1: Provider Foundation And Linear Migration

**Phase Goal:** Introduce the provider abstraction and move the existing linear progression into `LinearStageRouteProvider` without changing player-visible behavior.

**Phase Acceptance Criteria:**

- A new run still starts at Start, progresses through generated middle nodes, reaches Boss, then returns to lobby through the existing run-clear flow.
- `StageRouteManager` no longer calculates `currentStage + 1` directly.
- `StageManager.CompleteCurrentNode()` notifies route completion instead of choosing the next node.
- Existing save/load for linear mode still works at least as well as before.

## Files

- Create: `Assets/Script/Stage/Route/StageRouteMode.cs`
- Create: `Assets/Script/Stage/Route/IStageRouteProvider.cs`
- Create: `Assets/Script/Stage/Route/StageRunContext.cs`
- Create: `Assets/Script/Stage/Route/StageRouteSaveData.cs`
- Create: `Assets/Script/Stage/Route/StageRouteProviderFactory.cs`
- Create: `Assets/Script/Stage/Route/LinearStageRouteProvider.cs`
- Modify: `Assets/Script/Stage/StageRunConfiguration.cs`
- Modify: `Assets/Script/Stage/Nodes/StageNodeRuntimeData.cs`
- Modify: `Assets/Script/Stage/StageRouteManager.cs`
- Modify: `Assets/Script/Stage/StageManager.cs`
- Modify: `Assets/Script/Save/SaveData.cs`
- Modify: `Assets/Script/Save/SaveManager.cs`
- Modify: `Assets/Script/Core/GameInitializer.cs`
- Test: `Assets/Tests/Editor/StageRouteProviderTests.cs`

## Implementation Steps

- [ ] **Step 1: Add route mode enum**

Create `Assets/Script/Stage/Route/StageRouteMode.cs`.

```csharp
public enum StageRouteMode
{
    Linear,
    Dag,
    Tutorial,
    BossRush,
    PracticeBattle
}
```

- [ ] **Step 2: Add common route save data**

Create `Assets/Script/Stage/Route/StageRouteSaveData.cs`.

```csharp
using System;
using System.Collections.Generic;

[Serializable]
public class StageRouteSaveData
{
    public StageRouteMode routeMode = StageRouteMode.Linear;
    public string runId = string.Empty;
    public int seed;
    public string currentNodeUid = string.Empty;
    public List<StageNodeRuntimeData> generatedNodes = new List<StageNodeRuntimeData>();
    public LinearRouteSaveData linearState = new LinearRouteSaveData();
    public DagRouteSaveData dagState = new DagRouteSaveData();
    public TutorialRouteSaveData tutorialState = new TutorialRouteSaveData();
    public BossRushRouteSaveData bossRushState = new BossRushRouteSaveData();
    public PracticeBattleRouteSaveData practiceBattleState = new PracticeBattleRouteSaveData();
}

[Serializable]
public class LinearRouteSaveData
{
    public int currentStageNumber = StageRouteManager.StartStageNumber;
}

[Serializable]
public class DagRouteSaveData
{
    public List<string> visitedNodeUids = new List<string>();
}

[Serializable]
public class TutorialRouteSaveData
{
    public int tutorialStepIndex;
    public List<string> completedGateIds = new List<string>();
}

[Serializable]
public class BossRushRouteSaveData
{
    public int bossIndex;
}

[Serializable]
public class PracticeBattleRouteSaveData
{
    public bool completed;
}
```

- [ ] **Step 3: Add route context**

Create `Assets/Script/Stage/Route/StageRunContext.cs`.

```csharp
public class StageRunContext
{
    public StageRunContext(StageRunConfiguration config, int seed)
    {
        Config = config;
        Seed = seed;
    }

    public StageRunConfiguration Config { get; }
    public int Seed { get; }
}
```

- [ ] **Step 4: Add provider interface**

Create `Assets/Script/Stage/Route/IStageRouteProvider.cs`.

```csharp
using System.Collections.Generic;

public interface IStageRouteProvider
{
    StageRouteMode RouteMode { get; }
    StageNodeRuntimeData CurrentNode { get; }
    IReadOnlyList<StageNodeRuntimeData> AllNodes { get; }
    bool IsRunCompleted { get; }
    bool ShouldAutoEnterCurrentNode { get; }

    void Initialize(StageRunContext context);
    void Restore(StageRunContext context, StageRouteSaveData saveData);
    IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes();
    bool CanSelectNode(string nodeUid);
    bool SelectNode(string nodeUid);
    void NotifyNodeCompleted(string nodeUid);
    StageRouteSaveData CaptureSaveData();
}
```

- [ ] **Step 5: Extend `StageRunConfiguration` conservatively**

Modify `Assets/Script/Stage/StageRunConfiguration.cs`.

Required final shape for Phase 1:

```csharp
using UnityEngine;

[CreateAssetMenu(fileName = "StageRunConfiguration", menuName = "ScriptableData/Stage/Stage Run Configuration")]
public class StageRunConfiguration : ScriptableObject
{
    [Header("Run Identity")]
    public string runId = "default_linear";
    public StageRouteMode routeMode = StageRouteMode.Linear;

    [Header("Stage Structure")]
    [Tooltip("최종 스테이지 번호. 예: 2이면 Start(1) -> Boss(2), 9이면 기존 구조.")]
    [Min(2)] public int finalStageNumber = 9;

    [Header("Node Definitions")]
    public StageNodeDefinition startNode;
    public StageNodeDefinition finalBossNode;
    public StageNodeGenerationTable middleNodeTable;
}
```

- [ ] **Step 6: Extend `StageNodeRuntimeData` without breaking old code**

Modify `Assets/Script/Stage/Nodes/StageNodeRuntimeData.cs`.

Required additions:

```csharp
[SerializeField] private string nodeUid;
[SerializeField] private int depth;
[SerializeField] private int lane;
[SerializeField] private List<string> parentNodeUids = new List<string>();
[SerializeField] private List<string> childNodeUids = new List<string>();
[SerializeField] private List<string> tags = new List<string>();

public string NodeUid => nodeUid;
public int Depth => depth;
public int Lane => lane;
public IReadOnlyList<string> ParentNodeUids => parentNodeUids;
public IReadOnlyList<string> ChildNodeUids => childNodeUids;
public IReadOnlyList<string> Tags => tags;
```

Required behavior:

- Existing constructor `StageNodeRuntimeData(int stageNumber, StageNodeDefinition definition)` must keep working.
- In that constructor, set `nodeUid = $"stage_{stageNumber}"`, `depth = stageNumber - 1`, and `lane = 0`.
- Add a second constructor for provider-generated nodes:

```csharp
public StageNodeRuntimeData(string nodeUid, int stageNumber, int depth, int lane, StageNodeDefinition definition)
```

- Add these methods:

```csharp
public void SetRouteLinks(IEnumerable<string> parentUids, IEnumerable<string> childUids)
public void AddChild(string childUid)
public void AddParent(string parentUid)
public void AddTag(string tag)
public void ClearCompletionForRestore()
```

Implementation notes:

- `SetRouteLinks()` must replace lists, not append.
- `AddChild()` and `AddParent()` must avoid duplicates.
- `ClearCompletionForRestore()` exists only if tests need to rebuild state; otherwise keep completion as serialized.

- [ ] **Step 7: Implement `LinearStageRouteProvider`**

Create `Assets/Script/Stage/Route/LinearStageRouteProvider.cs`.

Required behavior:

- Generate exactly the same sequence as current `StageRouteManager.BuildStageRun()`.
- Use `StageRunConfiguration.startNode`, `middleNodeTable`, and `finalBossNode`.
- Use fallback node definitions supplied by `StageRouteManager` through delegate callbacks, or move fallback resolution into a small helper owned by `StageRouteManager`.
- `NotifyNodeCompleted()` marks current node completed, then advances to the next node if any.
- `IsRunCompleted` becomes true after completing the final node.
- `ShouldAutoEnterCurrentNode` returns true.

Required public constructor:

```csharp
public LinearStageRouteProvider(
    System.Func<StageNodeDefinition> resolveStartNode,
    System.Func<int, StageNodeDefinition> resolveMiddleNode,
    System.Func<StageNodeDefinition> resolveBossNode)
```

- [ ] **Step 8: Add provider factory**

Create `Assets/Script/Stage/Route/StageRouteProviderFactory.cs`.

For Phase 1, only `Linear` is implemented:

```csharp
public static class StageRouteProviderFactory
{
    public static IStageRouteProvider Create(
        StageRunConfiguration config,
        System.Func<StageNodeDefinition> resolveStartNode,
        System.Func<int, StageNodeDefinition> resolveMiddleNode,
        System.Func<StageNodeDefinition> resolveBossNode)
    {
        StageRouteMode mode = config != null ? config.routeMode : StageRouteMode.Linear;
        switch (mode)
        {
            case StageRouteMode.Linear:
                return new LinearStageRouteProvider(resolveStartNode, resolveMiddleNode, resolveBossNode);
            default:
                throw new System.NotSupportedException($"Route mode [{mode}] is not implemented yet.");
        }
    }
}
```

- [ ] **Step 9: Refactor `StageRouteManager` to delegate route state**

Modify `Assets/Script/Stage/StageRouteManager.cs`.

Required changes:

- Add `private IStageRouteProvider routeProvider;`.
- Keep `public int currentStage` for compatibility, but update it from `routeProvider.CurrentNode.StageNumber`.
- Keep `GeneratedStageNodes`, but return `routeProvider.AllNodes` when provider exists.
- Replace `BuildStageRun()` with provider creation and initialization.
- Replace `MoveToNextNode()` with `NotifyNodeCompleted(string nodeUid)`.
- Keep a compatibility `MoveToNextNode()` method temporarily, but make it call `NotifyNodeCompleted(CurrentNode.NodeUid)` and log a warning once.
- Add:

```csharp
public StageNodeRuntimeData CurrentNode => routeProvider != null ? routeProvider.CurrentNode : null;
public IReadOnlyList<StageNodeRuntimeData> GetSelectableNextNodes()
public bool SelectNode(string nodeUid)
public StageRouteSaveData CaptureSaveData()
public void RestoreFromSave(StageRouteSaveData saveData)
```

Required event set:

```csharp
public event System.Action OnRouteChanged;
public event System.Action<StageNodeRuntimeData> OnCurrentNodeChanged;
public event System.Action<StageNodeRuntimeData> OnNodeCompleted;
public event System.Action OnRunCleared;
```

- [ ] **Step 10: Refactor `StageManager.CompleteCurrentNode()`**

Modify `Assets/Script/Stage/StageManager.cs`.

Required behavior:

- `StageManager` still marks the current node completed locally.
- It must call:

```csharp
StageRouteManager.Instance.NotifyNodeCompleted(currentNodeData.NodeUid);
```

- It must not call `MoveToNextNode()` except through the temporary compatibility path if compilation requires it.

- [ ] **Step 11: Save route data while preserving old fields**

Modify `Assets/Script/Save/SaveData.cs`.

Add this field to `StageSaveData`:

```csharp
public StageRouteSaveData routeData = new StageRouteSaveData();
```

Modify `Assets/Script/Save/SaveManager.cs`.

Required behavior:

- Save `data.StageProgressData.StageData.routeData = StageRouteManager.Instance.CaptureSaveData();`
- Also keep writing `currentStage`, `currentStageNumber`, `generatedSeed`, and `generatedNodes` for backward compatibility.

- [ ] **Step 12: Load route data with fallback**

Modify `Assets/Script/Core/GameInitializer.cs`.

Required behavior:

- If `save.StageProgressData.StageData.routeData` exists and contains generated nodes or a non-empty `currentNodeUid`, call:

```csharp
StageRouteManager.Instance.RestoreFromSave(save.StageProgressData.StageData.routeData);
```

- Otherwise keep the old call:

```csharp
StageRouteManager.Instance.InitializeFromLoad(save.StageProgressData.StageData.currentStageNumber, save.StageProgressData.StageData.generatedSeed);
```

- [ ] **Step 13: Add editor tests for linear provider**

Create `Assets/Tests/Editor/StageRouteProviderTests.cs`.

Required test cases:

- Linear provider creates Start, middle nodes, Boss.
- Completing each node advances to the next node.
- Completing final node sets `IsRunCompleted`.
- Captured save data contains `routeMode`, `seed`, `currentNodeUid`, and generated nodes.

- [ ] **Step 14: Run verification**

Run:

```bash
dotnet --version
```

Then run Unity Editor tests manually if command-line Unity is not configured.

Expected:

- C# compiles in Unity.
- Existing linear play flow still reaches boss and returns to lobby.

## Unity Editor Work After Phase 1

After Codex finishes Phase 1, do these in Unity Editor:

- [ ] Open the project and wait for scripts to compile.
- [ ] Open each existing `StageRunConfiguration` asset under `Assets/ScriptableData/Stage`.
- [ ] Set `runId` to a stable unique value such as `default_linear`.
- [ ] Set `routeMode` to `Linear`.
- [ ] Confirm `finalStageNumber`, `startNode`, `finalBossNode`, and `middleNodeTable` are still assigned.
- [ ] Enter Play Mode from the normal new-run flow.
- [ ] Confirm the run starts, advances automatically, saves, loads, and clears.
- [ ] If a serialized field appears missing, reassign the same asset reference manually and save the scene/prefab.

---

# Phase 2: DAG Provider And Temporary Node Selection UI

**Phase Goal:** Add playable DAG progression with selectable next nodes, generated depth/lane layout, and temporary button-based node selection.

**Phase Acceptance Criteria:**

- A `StageRunConfiguration` with `routeMode = Dag` generates a deterministic DAG from seed.
- The player can choose from selectable child nodes.
- Completed nodes stay completed.
- Locked nodes cannot be selected.
- Boss completion clears the run.
- Temporary UI is enough to play from Start to Boss; polished map visuals are not required yet.

## Files

- Create: `Assets/Script/Stage/Route/DagStageRouteProvider.cs`
- Create: `Assets/Script/Stage/Route/DagStageRouteGenerator.cs`
- Create: `Assets/Script/Stage/Route/StageNodeViewState.cs`
- Create: `Assets/Script/UI/StageRouteSelectionUI.cs`
- Modify: `Assets/Script/Stage/StageRunConfiguration.cs`
- Modify: `Assets/Script/Stage/Route/StageRouteProviderFactory.cs`
- Modify: `Assets/Script/Stage/StageRouteManager.cs`
- Modify: `Assets/Script/Map/MapManager.cs` only if event forwarding is needed
- Test: `Assets/Tests/Editor/DagStageRouteProviderTests.cs`

## Implementation Steps

- [ ] **Step 1: Add DAG config fields**

Modify `Assets/Script/Stage/StageRunConfiguration.cs`.

Add under `[Header("DAG Route Settings")]`:

```csharp
[Min(2)] public int dagFinalDepth = 5;
public Vector2Int dagNodesPerDepthRange = new Vector2Int(2, 3);
[Min(1)] public int dagMaxOutgoingBranches = 2;
[Min(1)] public int dagMaxIncomingBranches = 2;
public bool dagAllowPathMerge = true;
```

Rules:

- `dagFinalDepth` includes Start depth `0` and Boss final depth.
- Start has one node at depth `0`.
- Boss has one node at `dagFinalDepth`.
- Middle nodes are generated for depths `1` through `dagFinalDepth - 1`.

- [ ] **Step 2: Add node view state enum**

Create `Assets/Script/Stage/Route/StageNodeViewState.cs`.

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

- [ ] **Step 3: Implement deterministic DAG generator**

Create `Assets/Script/Stage/Route/DagStageRouteGenerator.cs`.

Required API:

```csharp
using System.Collections.Generic;

public static class DagStageRouteGenerator
{
    public static List<StageNodeRuntimeData> Generate(
        StageRunContext context,
        System.Func<StageNodeDefinition> resolveStartNode,
        System.Func<int, StageNodeDefinition> resolveMiddleNode,
        System.Func<StageNodeDefinition> resolveBossNode)
}
```

Required generation algorithm:

1. Use `UnityEngine.Random.InitState(context.Seed)` and restore previous random state at the end.
2. Create Start node:
   - `nodeUid = "dag_0_0_start"`
   - `stageNumber = 1`
   - `depth = 0`
   - `lane = 0`
3. For each middle depth, create `Random.Range(min, max + 1)` nodes.
4. For each node, assign stable uid:
   - `dag_{depth}_{lane}_{nodeId}`
5. Create Boss node at final depth:
   - `nodeUid = $"dag_{finalDepth}_0_boss"`
6. Connect every node at depth `d` to one or more nodes at depth `d + 1`.
7. Ensure every next-depth node has at least one parent.
8. Ensure all middle nodes have at least one child.
9. Do not connect across non-adjacent depths in Phase 2.

- [ ] **Step 4: Implement `DagStageRouteProvider`**

Create `Assets/Script/Stage/Route/DagStageRouteProvider.cs`.

Required behavior:

- `RouteMode` returns `StageRouteMode.Dag`.
- `ShouldAutoEnterCurrentNode` returns false after a completed node when there are choices.
- `Initialize()` generates DAG nodes and sets current node to Start.
- Start node may auto-enter; after Start completes, selectable next nodes are shown.
- `GetSelectableNextNodes()` returns only uncompleted children of the completed current node.
- `CanSelectNode()` returns true only for `GetSelectableNextNodes()`.
- `SelectNode()` changes current node only if selectable.
- `NotifyNodeCompleted()` marks that node completed.
- If completed node is Boss, `IsRunCompleted = true`.
- `CaptureSaveData()` stores route mode, run id, seed, current node uid, generated nodes, and visited node uids.
- `Restore()` rebuilds dictionaries from saved generated nodes and restores current node.

- [ ] **Step 5: Register DAG provider**

Modify `Assets/Script/Stage/Route/StageRouteProviderFactory.cs`.

Add:

```csharp
case StageRouteMode.Dag:
    return new DagStageRouteProvider(resolveStartNode, resolveMiddleNode, resolveBossNode);
```

- [ ] **Step 6: Add view-state API to `StageRouteManager`**

Modify `Assets/Script/Stage/StageRouteManager.cs`.

Add:

```csharp
public StageNodeViewState GetNodeViewState(string nodeUid)
```

Rules:

- Completed node -> `Completed`
- Current node -> `Current`
- Node in selectable list -> `Selectable`
- Otherwise -> `Locked`

- [ ] **Step 7: Ensure selected nodes execute**

Modify `StageRouteManager.SelectNode(string nodeUid)`.

Required behavior:

- Call provider `SelectNode(nodeUid)`.
- If selection succeeds, update `currentStage`.
- Invoke `OnCurrentNodeChanged`.
- Execute current node through `StageManager.ExecuteNode(CurrentNode)`.
- Invoke `OnRouteChanged`.

- [ ] **Step 8: Add temporary route selection UI**

Create `Assets/Script/UI/StageRouteSelectionUI.cs`.

Required behavior:

- MonoBehaviour with serialized fields:
  - `Transform buttonContainer`
  - `Button buttonPrefab`
  - `GameObject root`
- Subscribe to `StageRouteManager.OnRouteChanged`.
- Show `root` only when there are selectable nodes and the run is not completed.
- For each selectable node, instantiate a button.
- Button text format:

```text
{DisplayName} ({NodeType})
```

- On click, call:

```csharp
StageRouteManager.Instance.SelectNode(node.NodeUid);
```

- [ ] **Step 9: Prevent automatic execution when DAG waits for selection**

Modify `StageRouteManager.NotifyNodeCompleted()`.

Required behavior:

- After provider handles completion:
  - If run completed, invoke `OnRunCleared`.
  - Else if provider has exactly one selectable node and provider wants auto advance, select/execute it.
  - Else invoke `OnRouteChanged` and wait for UI selection.

For Phase 2:

- Linear provider should auto-advance.
- DAG provider should wait for selection after completing Start or any non-final node.

- [ ] **Step 10: Add DAG tests**

Create `Assets/Tests/Editor/DagStageRouteProviderTests.cs`.

Required test cases:

- Same seed produces same node uid sequence and same edges.
- Every non-start node has at least one parent.
- Every non-boss node has at least one child.
- Only current completed node's children are selectable.
- Selecting a locked node returns false.
- Completing boss sets `IsRunCompleted`.

- [ ] **Step 11: Run verification**

Expected:

- Unity compiles.
- Linear mode still works.
- DAG mode works with temporary buttons from Start to Boss.

## Unity Editor Work After Phase 2

After Codex finishes Phase 2, do these in Unity Editor:

- [ ] Create or duplicate a `StageRunConfiguration` asset for DAG mode.
- [ ] Set `runId` to a stable value such as `default_dag`.
- [ ] Set `routeMode` to `Dag`.
- [ ] Assign `startNode`, `finalBossNode`, and `middleNodeTable`.
- [ ] Set `dagFinalDepth` to `5` for initial testing.
- [ ] Set `dagNodesPerDepthRange` to `(2, 3)`.
- [ ] Set `dagMaxOutgoingBranches` to `2`.
- [ ] Set `dagMaxIncomingBranches` to `2`.
- [ ] Add a Canvas panel for temporary route selection.
- [ ] Add `StageRouteSelectionUI` to that panel.
- [ ] Assign `root`, `buttonContainer`, and a simple `Button` prefab with a `Text` or `TMP_Text` child.
- [ ] Start a new run using the DAG configuration.
- [ ] Confirm selectable buttons appear after Start completes.
- [ ] Choose nodes until Boss.
- [ ] Confirm Boss clear returns to lobby.

---

# Phase 3: Complete Save/Load, Special Providers, And Final Route UI

**Phase Goal:** Finish the full design document by adding provider-specific save/restore, Practice Battle, Boss Rush, Tutorial route providers, and a provider-aware route UI suitable for DAG and non-DAG modes.

**Phase Acceptance Criteria:**

- DAG save/load works mid-run and preserves completed nodes, current node, selectable nodes, and generated graph.
- Practice Battle, Boss Rush, and Tutorial route modes are implemented through providers.
- Main progression code contains no route-mode-specific branches except provider factory creation.
- UI uses provider data and view state instead of inferring state from stage numbers.
- Old linear saves can still load through fallback path.

## Files

- Create: `Assets/Script/Stage/Route/PracticeBattleRouteProvider.cs`
- Create: `Assets/Script/Stage/Route/BossRushRouteProvider.cs`
- Create: `Assets/Script/Stage/Route/TutorialRouteProvider.cs`
- Create: `Assets/Script/UI/StageMapNodeView.cs`
- Create: `Assets/Script/UI/StageMapRouteUI.cs`
- Modify: `Assets/Script/Stage/StageRunConfiguration.cs`
- Modify: `Assets/Script/Stage/Route/StageRouteProviderFactory.cs`
- Modify: `Assets/Script/Stage/StageRouteManager.cs`
- Modify: `Assets/Script/Save/SaveManager.cs`
- Modify: `Assets/Script/Core/GameInitializer.cs`
- Test: `Assets/Tests/Editor/SpecialRouteProviderTests.cs`
- Test: `Assets/Tests/Editor/StageRouteSaveLoadTests.cs`

## Implementation Steps

- [ ] **Step 1: Add special route config fields**

Modify `Assets/Script/Stage/StageRunConfiguration.cs`.

Add:

```csharp
using System.Collections.Generic;
```

Add fields:

```csharp
[Header("Fixed Route Settings")]
public List<StageNodeDefinition> fixedNodes = new List<StageNodeDefinition>();

[Header("Practice Battle Settings")]
public StageNodeDefinition practiceBattleNode;

[Header("Boss Rush Settings")]
public List<StageNodeDefinition> bossRushBossNodes = new List<StageNodeDefinition>();
public StageNodeDefinition bossRushRewardNode;

[Header("Tutorial Settings")]
public List<StageNodeDefinition> tutorialNodes = new List<StageNodeDefinition>();
```

Rules:

- Linear may use `fixedNodes` if populated; otherwise it keeps generated start/middle/boss behavior.
- Practice uses `practiceBattleNode`, falling back to normal battle node if null.
- Boss Rush uses `bossRushBossNodes`; if empty, use `finalBossNode`.
- Tutorial uses `tutorialNodes`; if empty, use `fixedNodes`.

- [ ] **Step 2: Implement Practice Battle provider**

Create `Assets/Script/Stage/Route/PracticeBattleRouteProvider.cs`.

Required behavior:

- Generates exactly one node.
- Completing the node sets `IsRunCompleted = true`.
- `CaptureSaveData()` records completed state.
- `ShouldAutoEnterCurrentNode` returns true.

- [ ] **Step 3: Implement Boss Rush provider**

Create `Assets/Script/Stage/Route/BossRushRouteProvider.cs`.

Required behavior:

- Generates a linear sequence:
  - Boss 1
  - optional reward
  - Boss 2
  - optional reward
  - Boss N
- Completing a node auto-advances to the next.
- Completing final boss sets `IsRunCompleted = true`.
- Save data stores `bossIndex` and current node uid.

- [ ] **Step 4: Implement Tutorial provider**

Create `Assets/Script/Stage/Route/TutorialRouteProvider.cs`.

Required behavior:

- Generates a fixed linear sequence from `tutorialNodes`.
- If no tutorial nodes are assigned, generate from `fixedNodes`.
- Supports locked steps by checking node tags:
  - `gate:{id}` means the provider waits until `CompleteTutorialGate(id)` is called.
- Add this method to provider:

```csharp
public void CompleteTutorialGate(string gateId)
```

- Add passthrough to `StageRouteManager`:

```csharp
public void CompleteTutorialGate(string gateId)
```

- If current provider is not tutorial, the passthrough should do nothing and log a warning.

- [ ] **Step 5: Register special providers**

Modify `Assets/Script/Stage/Route/StageRouteProviderFactory.cs`.

Add cases:

```csharp
case StageRouteMode.PracticeBattle:
    return new PracticeBattleRouteProvider(resolveMiddleNode);
case StageRouteMode.BossRush:
    return new BossRushRouteProvider(resolveBossNode, resolveMiddleNode);
case StageRouteMode.Tutorial:
    return new TutorialRouteProvider(resolveStartNode, resolveMiddleNode);
```

- [ ] **Step 6: Complete robust save/load**

Modify `Assets/Script/Save/SaveManager.cs` and `Assets/Script/Core/GameInitializer.cs`.

Required behavior:

- Saving always uses `StageRouteManager.CaptureSaveData()`.
- Loading always prefers `routeData`.
- Old save fallback remains only for saves where `routeData` is null/empty.
- On restore, every `StageNodeRuntimeData` must have its `StageNodeDefinition` rebound using `nodeId`.

If a full resolver does not exist yet, implement a local resolver in `StageRouteManager`:

```csharp
private StageNodeDefinition ResolveDefinitionByNodeId(string nodeId)
```

Resolution order:

1. `stageRunConfiguration.startNode`
2. `stageRunConfiguration.finalBossNode`
3. nodes inside `fixedNodes`
4. nodes inside `tutorialNodes`
5. nodes inside `bossRushBossNodes`
6. `practiceBattleNode`
7. fallback runtime definitions by known node ids: `start`, `battle`, `elite_battle`, `shop`, `upgrade`, `reward`, `rest`, `special_event`, `boss`

- [ ] **Step 7: Add final route map node view**

Create `Assets/Script/UI/StageMapNodeView.cs`.

Required behavior:

- Serialized fields:
  - `Button button`
  - `TextMeshProUGUI titleText`
  - `Image stateImage`
  - optional `Image iconImage`
- Public method:

```csharp
public void Bind(StageNodeRuntimeData node, StageNodeViewState state, System.Action<string> onClick)
```

Rules:

- Clickable only in `Selectable` state.
- Title uses `node.DisplayName`.
- Visual state must differ for Completed, Current, Selectable, Locked, Hidden.

- [ ] **Step 8: Add final route map UI**

Create `Assets/Script/UI/StageMapRouteUI.cs`.

Required behavior:

- Serialized fields:
  - `RectTransform nodeContainer`
  - `StageMapNodeView nodePrefab`
  - `Vector2 nodeSpacing = new Vector2(180f, 120f)`
  - `GameObject root`
- Subscribe to `StageRouteManager.OnRouteChanged` and `OnCurrentNodeChanged`.
- For every node in `StageRouteManager.GeneratedStageNodes`, instantiate/bind a node view.
- Position:

```text
x = node.Lane * nodeSpacing.x
y = -node.Depth * nodeSpacing.y
```

- On selectable node click, call `StageRouteManager.SelectNode(nodeUid)`.
- Phase 3 may omit polished connection lines if node selection and state display are correct. If lines are added, they must use `ChildNodeUids`.

- [ ] **Step 9: Retire temporary UI from normal scenes**

Keep `StageRouteSelectionUI` available for debug, but do not require it in production flow once `StageMapRouteUI` is assigned.

- [ ] **Step 10: Add special provider tests**

Create `Assets/Tests/Editor/SpecialRouteProviderTests.cs`.

Required test cases:

- Practice battle completes after one node.
- Boss rush creates boss/reward/boss sequence when reward node exists.
- Boss rush completes after final boss.
- Tutorial follows assigned fixed order.
- Tutorial gate prevents auto-advance until gate is completed.

- [ ] **Step 11: Add save/load tests**

Create `Assets/Tests/Editor/StageRouteSaveLoadTests.cs`.

Required test cases:

- DAG save after completing one node restores completed node and current node.
- DAG restored route returns the same selectable nodes.
- Linear old-save fallback still initializes.
- Boss rush save restores current boss index.

- [ ] **Step 12: Run final verification**

Expected:

- Unity compiles.
- Linear mode works.
- DAG mode works.
- Save/load works in DAG mid-run.
- Practice mode clears after one battle.
- Boss Rush clears after final boss.
- Tutorial fixed sequence runs through assigned nodes.

## Unity Editor Work After Phase 3

After Codex finishes Phase 3, do these in Unity Editor:

- [ ] Open all `StageRunConfiguration` assets and verify `runId` values are unique.
- [ ] For Linear configs, keep `routeMode = Linear`.
- [ ] For DAG configs, verify DAG settings and node tables are assigned.
- [ ] Create a Practice config:
  - `routeMode = PracticeBattle`
  - assign `practiceBattleNode`
- [ ] Create a Boss Rush config:
  - `routeMode = BossRush`
  - assign `bossRushBossNodes`
  - optionally assign `bossRushRewardNode`
- [ ] Create a Tutorial config:
  - `routeMode = Tutorial`
  - assign `tutorialNodes` in exact order
- [ ] Add `StageMapRouteUI` to the map/progression canvas.
- [ ] Assign `root`, `nodeContainer`, and `nodePrefab`.
- [ ] Build a `StageMapNodeView` prefab with a Button, TMP text, and state image.
- [ ] Disable or remove normal-scene usage of the temporary `StageRouteSelectionUI` unless you want debug fallback.
- [ ] Test each route mode from the lobby or debug run selector.
- [ ] For DAG mode, start a run, clear one or two nodes, save, exit Play Mode, load, and confirm the same route state returns.
- [ ] Save modified scenes, prefabs, and ScriptableObject assets.

---

# Final Completion Definition

The original design document is considered fully implemented only when all of these are true:

- `StageRouteManager` delegates route decisions to `IStageRouteProvider`.
- `StageManager` executes nodes and reports completion, but does not decide next route.
- Linear, DAG, Tutorial, Boss Rush, and Practice Battle modes exist as providers.
- DAG route generation is seed-based and restorable.
- UI can display all provider nodes and selectable state through route APIs.
- Save/load captures provider route state and restores node definitions by `nodeId`.
- Existing linear content still works.
- Unity Editor assets exist for every intended route mode.
