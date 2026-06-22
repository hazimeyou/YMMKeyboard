# YMMKeyboard Action List

This document summarizes the action surface currently registered in `ActionCatalog` and the executor kind used by each action.

Definitions:

- `ImplementationKind`: code path used by the executor
- `CommandStatus`: confidence level for command binding lookup
- `Confirmed`: verified command binding exists in YMM4 v4.53.0.5 Lite
- `Fallback`: a fallback command candidate exists
- `N/A`: not command-based

## Timeline

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| Action | `timeline.play` | `Command` | `Confirmed` | Confirmed command: `蜀咲函/荳譎ょ●豁｢` | - |
| Action | `timeline.stop` | `Command` | `Confirmed` | Confirmed command: `蛛懈ｭ｢` | - |
| Action | `timeline.seek.plus-frame` | `Command` | `Confirmed` | Direct command seek by frame | - |
| Action | `timeline.seek.minus-frame` | `Command` | `Confirmed` | Direct command seek by frame | - |
| Action | `timeline.go-start` | `Command` | `Confirmed` | Confirmed command: `蜍慕判縺ｮ蜈磯ｭ縺ｫ遘ｻ蜍描 | - |
| Action | `timeline.go-end` | `Command` | `Confirmed` | Confirmed command: `蜍慕判縺ｮ譛ｫ蟆ｾ縺ｫ遘ｻ蜍描 | - |
| Action | `timeline.zoom-in` | `Command` | `Confirmed` | Confirmed command: `繧ｿ繧､繝繝ｩ繧､繝ｳ繧呈僑螟ｧ` | - |
| Action | `timeline.zoom-out` | `Command` | `Confirmed` | Confirmed command: `繧ｿ繧､繝繝ｩ繧､繝ｳ繧堤ｸｮ蟆汁 | - |
| Action | `timeline.toggle-play` | `Partial` | `Fallback` | Fallback command exists, but action remains `Partial` | - |
| Action | `timeline.seek.plus-seconds` | `Partial` | `N/A` | Uses direct API fallback when command is unavailable | - |
| Action | `timeline.seek.minus-seconds` | `Partial` | `N/A` | Uses direct API fallback when command is unavailable | - |
| Action | `timeline.next-item` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `timeline.prev-item` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `timeline.selection-start` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `timeline.selection-end` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `timeline.layer-up` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `timeline.layer-down` | `Partial` | `Fallback` | Fallback command candidate only | - |

## Item

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| Action | `item.delete` | `Command` | `Confirmed` | Confirmed command: `蜑企勁` | - |
| Action | `item.copy` | `Command` | `Confirmed` | Confirmed command: `繧ｳ繝斐・` | - |
| Action | `item.paste` | `Command` | `Confirmed` | Confirmed command: `雋ｼ繧贋ｻ倥￠` | - |
| Action | `item.duplicate` | `Partial` | `Fallback` | Executes `繧ｳ繝斐・ -> 雋ｼ繧贋ｻ倥￠` fallback | - |
| Action | `item.split` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.move-front` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.move-back` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.layer-up` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.layer-down` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.enable-toggle` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.lock-toggle` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.length-extend` | `Partial` | `Fallback` | Fallback command candidate only | - |
| Action | `item.length-shrink` | `Partial` | `Fallback` | Fallback command candidate only | - |

## Item Parameter

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| Action | `item.parameter.adjust` | `Partial` | `N/A` | Reflection-based update on selected items | - |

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

- `Scale` maps to `Zoom`
- `Speed` maps to `PlaybackRate`
- `StartFrame` maps to `Frame`
- `EndFrame` maps to `Length` by adjusting `Length` relative to `Frame`
- `Volume` is item-type dependent and may not exist on every item
- `X / Y / Zoom / Opacity / Rotation` are `Animation`-typed on `TextItem`, so the executor must update them safely

## Shortcut

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| Action | `shortcut.send` | `Shortcut` | `N/A` | Uses `SendInput` through `WindowsInputSender` | - |
| Action | `other.key-a` | `Shortcut` | `N/A` | Sends `A` using the same input path | - |
| Action | `other.space` | `Shortcut` | `N/A` | Sends `Space` using the same input path | - |

Shortcut notes:

- `KeyGesture` is not used in the executor anymore
- Single keys, modifiers, sequence, key down, and key up all use the same Windows input sender path
- Foreground requirements can be enabled per scenario

## DirectApi

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| Action | `template.load` | `DirectApi` | `N/A` | Direct template action | - |
| Action | `other.test-event` | `DirectApi` | `N/A` | Legacy compatibility test action | - |
| Action | `other.run-full-action-test` | `DirectApi` | `N/A` | Opens the full action test wizard | - |

## Diagnostics

Diagnostics actions are excluded from the full action test wizard.

| ActionId | ImplementationKind | CommandStatus | Notes |
|---|---|---|---|
| Action | `diagnostics.command-list` | `DirectApi` | `N/A` | Logs the command binding list for environment verification | - |
| Action | `diagnostics.selected-item-type` | `DirectApi` | `N/A` | Logs the selected item type name | - |
| Action | `diagnostics.selected-item-properties` | `DirectApi` | `N/A` | Logs the selected item public properties | - |
| Action | `diagnostics.timeline-position` | `DirectApi` | `N/A` | Logs the current timeline position | - |
| Action | `diagnostics.foreground-state` | `DirectApi` | `N/A` | Logs whether YMM4 is foreground | - |

They are intended for environment verification and implementation investigation.

## Notes

- `timeline.play` / `timeline.stop` / `timeline.go-start` / `timeline.go-end` / `timeline.zoom-in` / `timeline.zoom-out` / `item.copy` / `item.paste` / `item.delete` were confirmed in YMM4 v4.53.0.5 Lite.
- `timeline.toggle-play` is still `Partial` even though a fallback command candidate is confirmed.
- `ExecutionResult` is the executor output status.
- `UserResult` is the manual test result stored by the wizard.
- `ActionCatalog` changes should be reflected in this document and in the corresponding tests together.


