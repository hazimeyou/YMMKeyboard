# Action Test Wizard

`other.run-full-action-test` opens the full action test wizard.
The wizard walks the current `ActionCatalog` in a manual-verification-friendly order.

## Start

1. Open YMM4.
2. Trigger `other.run-full-action-test` from a key assignment or the tool menu.
3. The wizard opens and loads all saved `ActionTest_*.json` files from `%LOCALAPPDATA%\YMMKeyboard\TestResults`.
4. By default, scenarios that already succeeded in past logs are hidden from the initial list.

## Display modes

The top of the wizard shows the current mode and three counters:

- `今回の対象`: scenarios currently shown in the list
- `成功済み除外`: scenarios hidden because they already succeeded in past logs
- `全シナリオ`: all scenarios discovered from `ActionCatalog`

Use these display modes:

- `未成功のみ`: show only scenarios that have not succeeded in past logs
- `全件`: show every scenario
- `成功済みのみ`: show only scenarios that already succeeded in past logs

The filter works by `ScenarioId`, not by `ActionId`.
That means `item.parameter.adjust.scale.plus10` can be excluded while `item.parameter.adjust.y.plus10` stays visible.

## Reset

The `成功済み除外をリセット` button disables the historical success exclusion for the current wizard session.
This lets you run the full list without deleting log files.

The historical logs are still kept on disk.

## What the wizard shows

- Current progress
- `ScenarioId`
- `ActionId`
- `Category`
- `ImplementationKind`
- `CommandStatus`
- Preparation steps
- Execution steps
- Expected result
- Notes
- Result buttons
- Memo field
- Previous / Next / Interrupt / Save

## Result storage

Results are saved under:

`%LOCALAPPDATA%\YMMKeyboard\TestResults`

Each session saves:

- `ActionTest_yyyyMMdd_HHmmss.json`
- `ActionTest_yyyyMMdd_HHmmss.md`

The JSON also records `ExcludedSucceededScenarioIds` so the next run can see which `ScenarioId` values were hidden.

## JSON / Markdown

- JSON is the structured source of truth.
- Markdown is the human-readable report.
- Both include `ScenarioId`, `ActionId`, `UserMemo`, `ExecutionResult`, `ExecutionMessage`, `ExecutorName`, `RequestedCommandName`, `ResolvedCommandName`, `CommandCandidates`, `CanExecute`, `ExecuteResult`, `TargetWindowTitle`, `ErrorMessage`, `ResolvedPropertyName`, `BeforeValue`, `AfterValue`, `ExceptionMessage`, and `LogFilePath`.
- The Markdown report also lists scenarios that were excluded because they had already succeeded in past logs.

## Result meanings

- `Success`: the manual check passed
- `Failure`: the manual check failed
- `Skipped`: not tested or intentionally skipped
- `Unconfirmed`: the action could not be confirmed

## ExecutionResult vs UserResult

- `ExecutionResult` is the executor output status.
- `UserResult` is the manual verdict selected in the wizard.
- A row can show `ExecutionResult = Succeeded` and `UserResult = Failure` when the code ran, but the visible effect was not confirmed.

## Memo field

The memo field is required for real verification work.
Use it for short observations such as:

- no visible change
- worked on `TextItem`
- worked only when YMM4 was foreground
- reaction was delayed
- need to recheck later

The memo is saved in JSON and Markdown.

## Target actions

The wizard includes the currently implemented, testable actions from `ActionCatalog`, including:

- timeline command actions
- item command actions
- item parameter actions
- shortcut actions
- shortcut command actions
- direct API actions

## Excluded actions

Diagnostics actions are excluded from the full verification flow:

- `diagnostics.command-list`
- `diagnostics.selected-item-type`
- `diagnostics.selected-item-properties`
- `diagnostics.timeline-position`
- `diagnostics.foreground-state`

`other.run-full-action-test` is also excluded from the wizard itself.

## Known limitations

- Some `Partial` actions rely on fallback commands or YMM4 context.
- `Animation`-typed item parameters are updated only within the safe reflection path.
- `Volume` may not exist on every item.
- `shortcut.send` is the dedicated input-sending path and does not try command execution.
- `shortcut.command` directly executes a known YMM4 command binding and is the preferred route when the command is already known.
- `shortcut.command` searches display names, internal command names, and command-catalog values from `CommandSettings.Default.KeyConfigs`; copy and paste also use alias candidates such as `Copy`, `Paste`, `TimelineCopy`, and `EditorPaste`.
- Tap, sequence, key down, and key up share the same shortcut execution pipeline.
- The input-sending path still depends on YMM4 focus and editor state.
- Scenarios that already succeeded in past logs are hidden from the next wizard run unless you reset the exclusion.

## Log locations

The latest run is easier to inspect from:

- JSON: `ActionTest_*.json`
- Markdown: `ActionTest_*.md`

For troubleshooting, also check the plugin log referenced in the saved result rows.
