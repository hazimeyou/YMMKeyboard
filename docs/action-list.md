# YMMKeyboard Action List

This document mirrors the current `ActionCatalog` and the executor behavior used by the plugin.

## Legend

- `ImplementationKind`
  - `Command`: uses a confirmed YMM command binding
  - `DirectApi`: uses a direct API or direct plugin call
  - `Shortcut`: sends keyboard input through the Windows input sender
  - `Partial`: uses a fallback path, reflection, or only works in limited contexts
- `CommandStatus`
  - `Confirmed`: confirmed in YMM4 v4.53.0.5 Lite
  - `Fallback`: a fallback command candidate exists
  - `N/A`: not command-based

## Timeline

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `timeline.play` | `Command` | `Confirmed` | Confirmed command: `再生/一時停止` |
| `timeline.stop` | `Command` | `Confirmed` | Confirmed command: `停止` |
| `timeline.toggle-play` | `Partial` | `Fallback` | Fallback command exists, but the action remains partial |
| `timeline.seek.plus-frame` | `Command` | `Confirmed` | Confirmed command: `次のフレームに移動` |
| `timeline.seek.minus-frame` | `Command` | `Confirmed` | Confirmed command: `前のフレームに移動` |
| `timeline.seek.plus-seconds` | `Partial` | `N/A` | Converts seconds to frames and uses the timeline seek fallback path |
| `timeline.seek.minus-seconds` | `Partial` | `N/A` | Converts seconds to frames and uses the timeline seek fallback path |
| `timeline.go-start` | `Command` | `Confirmed` | Confirmed command: `動画の先頭に移動` |
| `timeline.go-end` | `Command` | `Confirmed` | Confirmed command: `動画の末尾に移動` |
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
| `shortcut.send` | `Shortcut` | `N/A` | Pure key-send path. Activates YMM4 when requested, then sends input through `WindowsInputSender`. |
| `shortcut.command` | `Command` | `N/A` | Directly executes a named YMM4 command through the shared command executor path. `CommandName` is required. Resolution is based on `CommandSettings.Default.KeyConfigs` and `CommandType`, with display-name and alias matching. |
| `other.key-a` | `Shortcut` | `N/A` | Uses the same shortcut executor path as `shortcut.send` |
| `other.space` | `Shortcut` | `N/A` | Uses the same shortcut executor path as `shortcut.send` |

Shortcut notes:

- `KeyGesture` is not used in the executor
- `shortcut.send` does not try command resolution. It is the dedicated `SendInput` path.
- `shortcut.command` directly executes a named YMM4 command and requires `CommandName`
- `shortcut.command.play-toggle` was confirmed on YMM4 v4.53.0.6 Lite
- `shortcut.command.copy` and `shortcut.command.paste` now expand alias candidates such as `Copy`, `Paste`, `TimelineCopy`, `TimelinePaste`, `EditorCopy`, and `EditorPaste`
- `shortcut.command` searches display text, internal command name, `RoutedCommand.Name`, and `TextWithShortcut` values from the YMM command catalog
- If no command matches, the executor logs near candidates containing `copy`, `paste`, `clipboard`, `コピー`, or `貼り付け`
- `other.key-a` and `other.space` use the same shortcut executor path as `shortcut.send`
- `Command` and `Shortcut` are now separate execution modes in this area: `shortcut.command` is the direct command mode, and `shortcut.send` is the key-sending mode
- Tap, sequence, key down, and key up are all handled by the same shortcut executor
- The executor logs the target window, foreground state, requested send count, and actual send count
- Sequence mode inserts a fixed delay between strokes
- If `shortcut.command.copy` or `shortcut.command.paste` still fail after alias expansion, the next step should be a broader redesign of YMM command discovery rather than more local alias additions

## DirectApi

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| `template.load` | `DirectApi` | `N/A` | Direct template action |
| `other.test-event` | `DirectApi` | `N/A` | Legacy compatibility test action |
| `other.run-full-action-test` | `DirectApi` | `N/A` | Opens the full action test wizard |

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

- `timeline.play`, `timeline.stop`, `timeline.go-start`, `timeline.go-end`, `timeline.zoom-in`, `timeline.zoom-out`, `item.copy`, `item.paste`, and `item.delete` were confirmed in YMM4 v4.53.0.5 Lite.
- `timeline.toggle-play` has a confirmed fallback command candidate, but the action remains `Partial`.
- `ExecutionResult` is the executor status saved by the plugin.
- `UserResult` is the manual result selected in the wizard.
- Keep this document in sync with `ActionCatalog`, the action test wizard, and the result-store tests.
