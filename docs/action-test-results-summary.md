# Action Test Results Summary

## Date

- 2026-06-26

## Summary

- Key-send based shortcut actions were removed from the product direction.
- Remaining shortcut support is `shortcut.command`, which executes YMM command bindings directly.
- Timeline, ItemParameter, Template, Diagnostics, and the full action test wizard remain supported.

## Removed actions

- `shortcut.send`
- `other.key-a`
- `other.space`

These actions are no longer listed in `ActionCatalog`, the key-mapping UI, or the full action test wizard.

## Compatibility handling

- Old settings that still contain removed action IDs do not crash.
- They are treated as removed / unsupported actions.
- Execution returns a clear message such as:
  - `shortcut.send was removed. Use shortcut.command or dedicated action instead.`
- The key-mapping UI shows removed entries as deleted / unsupported so users can replace them.

## Wizard behavior

- Historical success exclusion still works by `ScenarioId`.
- Removed shortcut key-send scenarios are not generated anymore.
- The wizard keeps `shortcut.command` scenarios and the existing Timeline / Item / ItemParameter / Template scenarios.

## Current maintenance direction

- Prefer YMM command execution when a command binding exists.
- Prefer dedicated executors for Timeline, Item, ItemParameter, and Template actions.
- Do not add new synthetic key-send actions.

## Known limitations

- Some `Partial` actions still depend on YMM4 context or fallback behavior.
- `Volume` remains item-type dependent.
- `shortcut.command` still depends on the available YMM command bindings in the running build.

## Notes for maintainers

- Keep `docs/action-list.md`, `docs/action-test-wizard.md`, and the result-store format aligned with `ActionCatalog`.
- If you reintroduce any shortcut-related execution mode, document why command execution or a dedicated executor was not enough.
