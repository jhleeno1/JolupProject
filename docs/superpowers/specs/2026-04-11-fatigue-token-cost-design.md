# Fatigue Token Cost Design

## Summary

Change fatigue usage from the current "100-based pool with large integer costs" model to a fixed action-token model.

The intended player-facing rule is:

- Total fatigue per unit: `5`
- Attack action cost: `1`
- Defense action cost: `1.5`

To keep the implementation small and avoid introducing floating point logic, the combat system will use an internal doubled integer scale:

- Display fatigue `5` -> internal fatigue `10`
- Display attack cost `1` -> internal cost `2`
- Display defense cost `1.5` -> internal cost `3`

## Goals

- Preserve the requested attack/defense pacing without using `float`.
- Keep combat cost checks and cost subtraction integer-based.
- Limit changes to the fatigue/cost path and player-facing fatigue displays.

## Non-Goals

- No combat balance rework beyond the requested fatigue pacing change.
- No refactor of unrelated combat, relic, or flow systems.
- No new abstraction layer for resources or currencies.

## Current Relevant Structure

- `Unit.maxFatigue` and `Unit.currentFatigue` store the fatigue pool.
- `Action.cost` defines base action cost.
- `DeckAction.currentCombatCost` and `ActionInstance.currentCost` carry the combat-time cost.
- `Unit.EquipAction()` validates planned action costs against available fatigue.
- `BattleManager` subtracts fatigue when attack and defense actions execute.
- UI currently shows fatigue and cost values directly as integers.

## Chosen Approach

Use integer token scaling instead of fractional costs.

### Internal Rules

- Set unit fatigue data to internal token values.
- Set attack action costs to `2`.
- Set defense action costs to `3`.
- Keep all fatigue comparisons and subtractions as `int`.

### Display Rules

- Any fatigue pool display should convert internal tokens back to player-facing values.
- Any action cost display should convert internal token costs back to player-facing values.
- Whole values should render without `.0`.
- Half-step values should render with `.5`.

Examples:

- Internal `10 / 10` -> display `5 / 5`
- Internal cost `2` -> display `1`
- Internal cost `3` -> display `1.5`
- Internal remaining fatigue `1` -> display `0.5`

## Impacted Areas

### Data

- Unit fatigue values in ScriptableObject assets need to match the doubled internal scale.
- Action costs in ScriptableObject assets need to match the doubled internal scale.

### Runtime Logic

- Existing runtime cost checks can stay integer-based.
- Existing runtime cost subtraction can stay integer-based.
- Random action fill logic can stay integer-based.
- Planned action validation can stay integer-based.

### UI and Logs

- `DeckActionButton` cost text should show converted display values.
- `UnitStatusUI` fatigue text should show converted display values.
- Debug/status strings that expose fatigue directly should also use converted display values where practical.

## Risks

- If UI converts but asset values are not updated, gameplay pacing will be wrong.
- If some code paths still display raw internal values, players will see confusing numbers like `10` or `3`.
- If there are hidden systems assuming the old 100-based scale, balance could shift unexpectedly.

## Verification Criteria

The change is successful when all of the following are true:

1. A unit with internal fatigue `10` displays as `5`.
2. An attack action with internal cost `2` displays as `1`.
3. A defense action with internal cost `3` displays as `1.5`.
4. A unit can execute five attack actions from full fatigue.
5. A unit can execute three defense actions from full fatigue and have `0.5` display fatigue left.
6. Planning logic rejects actions that exceed the remaining internal fatigue.
7. Runtime execution subtracts the same internal costs that planning validated.

## Minimal Implementation Plan

1. Add a small formatting helper for fatigue/cost display values.
2. Update UI text that shows fatigue or action cost to use the helper.
3. Update status/debug text that exposes fatigue to use the same helper where needed.
4. Update relevant unit/action data values to doubled internal tokens.
5. Add a focused regression test for the conversion or fatigue planning rule before implementation.

## Assumptions

- The requested behavior applies globally to the current combat system, not only to one specific unit.
- Attack and defense costs are intended to become fixed standard values for now.
- Using internal doubled integers is acceptable as long as player-facing values remain `5`, `1`, and `1.5`.
