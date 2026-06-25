# Action Test Wizard

`other.run-full-action-test` opens the full action test wizard.
The wizard walks through the current `ActionCatalog` in a manual-verification-friendly order.

## Start

1. Open YMM4.
2. Trigger `other.run-full-action-test` from a key assignment or the tool menu.
3. The wizard opens and loads the latest saved results if they exist.
4. Scenarios that were marked `Success` in the latest saved run are excluded from the next test list.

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

## JSON / Markdown

- JSON is the structured source of truth.
- Markdown is the human-readable report.
- Both include `ScenarioId`, `ActionId`, `UserMemo`, `ExecutionResult`, `ExecutionMessage`, `ExecutorName`, `RequestedCommandName`, `ResolvedCommandName`, `CommandCandidates`, `CanExecute`, `ExecuteResult`, `TargetWindowTitle`, `ErrorMessage`, `ResolvedPropertyName`, `BeforeValue`, `AfterValue`, `ExceptionMessage`, and `LogFilePath`.

## Result meanings

- `Success`: the manual check passed
- `Failure`: the manual check failed
- `Skipped`: not tested or intentionally skipped
- `Unconfirmed`: the action could not be confirmed

## ExecutionResult vs UserResult

- `ExecutionResult` is the executor output status.
- `UserResult` is the manual verdict selected in the wizard.
- A row can show `ExecutionResult = Succeeded` and `UserResult = Failure` when the code ran, but the visible effect was not confirmed.

The Markdown report includes:

- `## 失敗項目`
- `## 実行成功だが手動判定は失敗`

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
- Shortcut actions first resolve confirmed YMM4 shortcut bindings, then fall back to input sending when needed.
- `shortcut.command` directly executes a known YMM4 command binding and is the preferred route when the command is already known.
- Tap, sequence, key down, and key up share the same shortcut execution pipeline.
- The fallback path still depends on YMM4 focus and editor state.
- Scenarios that already succeeded in the latest saved run are hidden from the next wizard run until a newer result set is saved.

## Log locations

The latest run is easier to inspect from:

- JSON: `ActionTest_*.json`
- Markdown: `ActionTest_*.md`

For troubleshooting, also check the plugin log referenced in the saved result rows.
