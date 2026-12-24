# YMMKeyboard Action List

This document mirrors the current `ActionCatalog` and the executor behavior used by the plugin.

## Legend

- `ImplementationKind`
  - `Command`: uses a confirmed YMM command binding
  - `DirectApi`: uses a direct API or direct plugin call
  - `Partial`: uses a fallback path, reflection, or only works in limited contexts
- `CommandStatus`
  - `Confirmed`: confirmed in YMM4 Lite real-device checks
  - `Fallback`: a fallback command candidate exists
  - `Unconfirmed`: command path exists but still needs real-device confirmation
  - `N/A`: not command-based

## Timeline

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `timeline.play` | `Command` | `Confirmed` | Confirmed command: `再生` |
| `timeline.stop` | `Command` | `Confirmed` | Confirmed command: `停止` |
| `timeline.toggle-play` | `Partial` | `Fallback` | Fallback command exists, but the action remains partial |
| `timeline.seek.plus-frame` | `Command` | `N/A` | Absolute preview seek via host, on-screen validation pending |
| `timeline.seek.minus-frame` | `Command` | `N/A` | Absolute preview seek via host, on-screen validation pending |
| `timeline.seek.plus-seconds` | `Partial` | `N/A` | Absolute preview seek via host, on-screen validation pending |
| `timeline.seek.minus-seconds` | `Partial` | `N/A` | Absolute preview seek via host, on-screen validation pending |
| `timeline.go-start` | `Command` | `N/A` | Absolute preview seek via host, on-screen validation pending |
| `timeline.go-end` | `Command` | `N/A` | Absolute preview seek via host, on-screen validation pending |
| `timeline.next-item` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `timeline.prev-item` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `timeline.selection-start` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `timeline.selection-end` | `Partial` | `Fallback` | Fallback command candidate exists, but it is still partial |
| `timeline.zoom-in` | `Command` | `Confirmed` | Confirmed command: `タイムラインを拡大` |
| `timeline.zoom-out` | `Command` | `Confirmed` | Confirmed command: `タイムラインを縮小` |
| `timeline.layer-up` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `timeline.layer-down` | `Partial` | `N/A` | Partial context action; no confirmed command binding |

## Item

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `item.delete` | `Command` | `Confirmed` | Confirmed command: `削除` |
| `item.copy` | `Command` | `Confirmed` | Confirmed command: `コピー` |
| `item.paste` | `Command` | `Confirmed` | Confirmed command: `貼り付け` |
| `item.duplicate` | `Partial` | `Fallback` | Implemented as `コピー -> 貼り付け` fallback |
| `item.split` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.move-front` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.move-back` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.layer-up` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.layer-down` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.enable-toggle` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.lock-toggle` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.length-extend` | `Partial` | `N/A` | Partial context action; no confirmed command binding |
| `item.length-shrink` | `Partial` | `N/A` | Partial context action; no confirmed command binding |

## Item Parameter

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `item.parameter.adjust` | `Partial` | `N/A` | Reflection-based update on the selected items |

Supported parameter names:

- `X`
- `Y`
- `Scale`
- `Opacity`
- `Rotation`
- `Speed`
- `Layer`
- `StartFrame`
- `EndFrame`
- `Length`
- `Volume`

Mapping notes:

- `Scale` resolves to `Zoom`
- `Speed` resolves to `PlaybackRate`
- `StartFrame` resolves to `Frame`
- `EndFrame` resolves to `Length` and is applied as `Length += delta`
- `X / Y / Zoom / Opacity / Rotation` are `Animation`-typed on `TextItem`
- `Animation`-typed members are updated through the safe `AddToEachValues(double)` path when available
- `Volume` is item-type dependent and may not exist on every item

## Shortcut

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `shortcut.command` | `Command` | `Unconfirmed` | Directly executes a named YMM4 command through the shared command executor path. `CommandName` is required. Resolution is based on `CommandSettings.Default.KeyConfigs` and `CommandType`, with display-name and alias matching. |

Shortcut notes:

- Key-send based actions were removed from the catalog
- Removed actions: `shortcut.send`, `other.key-a`, `other.space`
- Existing settings that still reference those removed actions do not crash; they return an unsupported result with a migration message
- `shortcut.command` directly executes a named YMM4 command and requires `CommandName`
- `shortcut.command` searches display text, internal command name, `RoutedCommand.Name`, and `TextWithShortcut` values from the YMM command catalog
- Timeline, Item, and Template actions should prefer direct executor or YMM command execution over synthetic key sending

## DirectApi

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `template.load` | `DirectApi` | `N/A` | Direct template action |
| `other.test-event` | `DirectApi` | `N/A` | Legacy compatibility test action |
| `other.run-full-action-test` | `DirectApi` | `N/A` | Opens the full action test wizard |

## ToolBox

The optional ToolBox category keeps command IDs and parameters in their original UI or device scope. A saved ID can be the command name itself or the legacy `toolbox.command` with `CommandName=…`. Reselect a [v3] menu entry to enable the guarded service route on the verified custom build. The v4 catalog remains assignment-only. See [compatibility and migration notes](investigation/toolbox-integration-poc.md) for build identities, target checks and test limits.

## Diagnostics

Diagnostics actions are intentionally excluded from the full action test wizard.

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `diagnostics.command-list` | `DirectApi` | `N/A` | Logs the current YMM command list |
| `diagnostics.selected-item-type` | `DirectApi` | `N/A` | Logs the selected item type name |
| `diagnostics.selected-item-properties` | `DirectApi` | `N/A` | Logs the selected item public properties |
| `diagnostics.timeline-position` | `DirectApi` | `N/A` | Logs the current timeline position |
| `diagnostics.foreground-state` | `DirectApi` | `N/A` | Logs whether YMM4 is foreground |

## Notes

- `timeline.play`, `timeline.stop`, `timeline.go-start`, `timeline.go-end`, `timeline.zoom-in`, `timeline.zoom-out`, `item.copy`, `item.paste`, and `item.delete` were confirmed in YMM4 Lite real-device checks.
- `timeline.toggle-play` has a confirmed fallback command candidate, but the action remains `Partial`.
- `ExecutionResult` is the executor status saved by the plugin.
- `UserResult` is the manual result selected in the wizard.
- Keep this document in sync with `ActionCatalog`, the action test wizard, and the result-store tests.
