# Action Test Results Summary

## Date

- 2026-06-23

## Environment

- YMM4: `ゆっくりMovieMaker v4.53.0.5 Lite`
- Selected item type: `YukkuriMovieMaker.Project.Items.TextItem`

## Latest analyzed result

- JSON: `ActionTest_20260623_211809.json`
- Markdown: `ActionTest_20260623_211809.md`

## Summary

- Success: 30
- Failure: 22
- Skipped: 0
- Unconfirmed: 0
- Partial Success: 17

## What is confirmed

- All `Command` actions passed.
- `timeline.play`, `timeline.stop`, `timeline.go-start`, `timeline.go-end`, `timeline.zoom-in`, `timeline.zoom-out`, `item.copy`, `item.paste`, and `item.delete` were confirmed in the latest real-device run.
- `item.parameter.adjust` successfully updated `X`, `Speed`, and `Length` in the latest log.
- The wizard stores both `ExecutionResult` and `UserResult`.
- `shortcut.send` first resolves confirmed YMM shortcut bindings and only falls back to the Windows input sender when no command matches.
- `shortcut.command` runs the confirmed YMM4 command binding directly and is the clearer path when the requested action is already a known command.
- `other.key-a` and `other.space` use the same shortcut execution pipeline as `shortcut.send`.

## What still needs real-device confirmation

- `item.parameter.adjust` on `Y`, `Scale`, `Opacity`, and `Rotation` now uses the safe `Animation.AddToEachValues(double)` path, but it still needs manual confirmation on more item types.
- `Volume` is item-type dependent.
- Shortcut actions first try the YMM4 command binding path, then fall back to input sending when needed.
- `shortcut.command` uses the direct command execution path and is often more stable than input sending when a matching command exists.
- The shortcut executor logs target window, foreground state, and requested versus actual send count.
- Some `Partial` actions remain fallback-based by design.

## Log interpretation

- `ExecutionResult` means the executor output status.
- `UserResult` means the manual verdict selected in the wizard.
- If `ExecutionResult = Succeeded` and `UserResult = Failure`, the code ran, but the visible effect was not confirmed.
- `ExecutionResult = Succeeded` and `UserResult = Failure` is common for shortcut key sending when the key press itself succeeded but the UI effect was not visible.

## Known limitations

- Diagnostics actions are excluded from the full wizard.
- `Animation`-typed members are updated only through the safe reflection path.
- `Volume` may not exist on every item type.
- Shortcut actions try to keep YMM4 foreground when possible, but they still depend on the app context when they fall back to input sending.

## Notes for maintainers

- Keep `docs/action-list.md`, `docs/action-test-wizard.md`, and the result-store format aligned with `ActionCatalog`.
- Update the scenario-factory tests if the wizard order changes.
