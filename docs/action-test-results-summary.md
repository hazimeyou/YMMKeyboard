# Action Test Results Summary

## 実施日

- 2026-06-22

## Environment

- YMM4: `ゆっくりMovieMaker v4.53.0.5 Lite`
- Selected item type: `YukkuriMovieMaker.Project.Items.TextItem`

## Latest analyzed result

- JSON: `ActionTest_20260622_213901.json`
- Markdown: `ActionTest_20260622_213901.md`

## Summary

- Success: 27
- Failure: 19
- Skipped: 4
- Unconfirmed: 2
- Partial Success: 16

## What is working

- All confirmed command actions passed.
- `timeline.play`, `timeline.stop`, `timeline.go-start`, `timeline.go-end`, `timeline.zoom-in`, `timeline.zoom-out`, `item.copy`, `item.paste`, and `item.delete` were confirmed in the latest manual run.
- `item.parameter.adjust` works for `Layer`, `StartFrame`, and `EndFrame`.
- The test wizard now stores `UserResult` separately from `ExecutionResult`.

## What still needs attention

- `Shortcut` actions now use the Windows input sender path directly, without `KeyGesture`.
- `item.parameter.adjust` still needs more runtime confirmation for `Y`, `Scale`, `Opacity`, `Rotation`, `Speed`, `Length`, and `Volume` on item types other than the current confirmed path.
- `Volume` is item-type dependent.
- Some `Partial` actions remain fallback-based by design.

## Log interpretation

- `ExecutionResult` means what the executor returned.
- `UserResult` means what the tester selected in the wizard.
- When `ExecutionResult = Succeeded` and `UserResult = Failure`, the code ran but the visible effect was not confirmed.

## Known limitations

- Diagnostics actions are excluded from the full wizard.
- Some actions are context-sensitive in YMM4 and may require the editor to be foreground.
- `Animation`-typed members should only be adjusted through the safe reflection path.

## Notes for maintainers

- Keep `docs/action-list.md`, the wizard docs, and the result-store format in sync with `ActionCatalog`.
- If the scenario order changes, update the scenario-factory tests at the same time.
