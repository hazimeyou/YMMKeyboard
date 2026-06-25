# Action Test Results Summary

## Date

- 2026-06-23

## Environment

- YMM4: `ゆっくりMovieMaker v4.53.0.5 Lite`
- Selected item type: `YukkuriMovieMaker.Project.Items.TextItem`

## Latest analyzed result

- JSON: `ActionTest_20260623_211809.json`
- Markdown: `ActionTest_20260623_211809.md`

## Latest shortcut.command follow-up

- JSON: `ActionTest_20260625_140414.json`
- Markdown: `ActionTest_20260625_140414.md`
- `shortcut.command.play-toggle` succeeded on YMM4 v4.53.0.6 Lite.
- `shortcut.command.copy` and `shortcut.command.paste` entered the command execution path correctly, but did not match the requested command names in that run.
- After that run, the executor was updated to search both display names and internal names from the YMM command catalog, and to keep alias candidates such as `Copy`, `Paste`, `TimelineCopy`, `TimelinePaste`, `EditorCopy`, and `EditorPaste`.
- Real-device confirmation is still needed for `shortcut.command.copy` and `shortcut.command.paste` after this alias and fallback update.

## Summary

- Success: 30
- Failure: 22
- Skipped: 0
- Unconfirmed: 0
- Partial Success: 17

## What is confirmed

- All `Command` actions passed in the latest real-device run.
- `timeline.play`, `timeline.stop`, `timeline.go-start`, `timeline.go-end`, `timeline.zoom-in`, `timeline.zoom-out`, `item.copy`, `item.paste`, and `item.delete` were confirmed.
- `item.parameter.adjust` successfully updated `X`, `Speed`, and `Length` in the latest log.
- The wizard stores both `ExecutionResult` and `UserResult`.
- `shortcut.send` is now a dedicated Windows input sender path.
- `shortcut.command` runs the confirmed YMM4 command binding directly and is the clearer path when the requested action is already a known command.
- `shortcut.command.play-toggle` is now confirmed on YMM4 v4.53.0.6 Lite.
- `other.key-a` and `other.space` use the same shortcut execution pipeline as `shortcut.send`.
- Past success history is now loaded from all saved `ActionTest_*.json` files, not only the latest run.
- The default wizard view hides scenarios whose `ScenarioId` already succeeded in history.

## What still needs real-device confirmation

- `item.parameter.adjust` on `Y`, `Scale`, `Opacity`, and `Rotation` still needs manual confirmation on more item types.
- `Volume` is item-type dependent.
- Shortcut actions still depend on YMM4 focus and editor state when they fall back to input sending.
- `shortcut.command` uses the direct command execution path and is often more stable than input sending when a matching command exists.
- If `shortcut.command.copy` or `shortcut.command.paste` still fail after alias expansion, the next step should be a wider redesign of YMM command discovery rather than more local alias additions.
- Some `Partial` actions remain fallback-based by design.

## Log interpretation

- `ExecutionResult` means the executor output status.
- `UserResult` means the manual verdict selected in the wizard.
- If `ExecutionResult = Succeeded` and `UserResult = Failure`, the code ran, but the visible effect was not confirmed.
- `ExecutionResult = Succeeded` and `UserResult = Failure` is common for shortcut key sending when the key press itself succeeded but the UI effect was not visible.

## Success exclusion behavior

- The wizard now loads historical success state from every saved `ActionTest_*.json` file.
- Scenarios are excluded by `ScenarioId`, not by `ActionId`.
- `ActionTestRun` saves the excluded `ScenarioId` values in `ExcludedSucceededScenarioIds`.
- The Markdown report includes a `## 成功済みのため今回除外した項目` section when the current run hid past successes.
- Use `全件` or `成功済み除外をリセット` when you want to recheck items that already succeeded.

## Known limitations

- Diagnostics actions are excluded from the full wizard.
- `Animation`-typed members are updated only through the safe reflection path.
- `Volume` may not exist on every item type.
- Shortcut actions try to keep YMM4 foreground when possible, but `shortcut.send` still depends on the app context because it uses input sending.

## Notes for maintainers

- Keep `docs/action-list.md`, `docs/action-test-wizard.md`, and the result-store format aligned with `ActionCatalog`.
- Update the scenario-factory tests if the wizard order changes.
