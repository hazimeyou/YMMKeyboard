# YMMKeyboard Action List

This document aligns with `ActionCatalog` and the executor split in code.

Definitions:

- `ImplementationKind`: the code-level implementation shape from `ActionImplementationKind`
- `CommandStatus`: whether the command binding was confirmed in YMM4 diagnostics
- `Confirmed`: verified command binding exists in YMM4 v4.53.0.5 Lite
- `Fallback`: command binding is used as a fallback candidate
- `Unconfirmed`: no command binding confirmed yet
- `N/A`: not command-based

## Timeline

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| 蜀咲函 | `timeline.play` | `Command` | `Confirmed` | `蜀咲函/荳譎ょ●豁｢` | `N/A` | `ActionCatalog` is `Command`. Executor prefers confirmed command. |
| 蛛懈ｭ｢ | `timeline.stop` | `Command` | `Confirmed` | `蛛懈ｭ｢` | `N/A` | `ActionCatalog` is `Command`. |
| 蜀咲函/荳譎ょ●豁｢ | `timeline.toggle-play` | `Partial` | `Fallback` | `N/A` | `蜀咲函/荳譎ょ●豁｢` | Command candidate exists only as fallback, so the action remains `Partial`. |
| 1繝輔Ξ繝ｼ繝騾ｲ繧 | `timeline.seek.plus-frame` | `Command` | `Confirmed` | `谺｡縺ｮ繝輔Ξ繝ｼ繝縺ｫ遘ｻ蜍描 | `N/A` | Legacy name: `繧ｷ繝ｼ繧ｯ繝舌・繧帝ｲ繧√ｋ`. |
| 1繝輔Ξ繝ｼ繝謌ｻ繧・| `timeline.seek.minus-frame` | `Command` | `Confirmed` | `蜑阪・繝輔Ξ繝ｼ繝縺ｫ遘ｻ蜍描 | `N/A` | Legacy name: `繧ｷ繝ｼ繧ｯ繝舌・繧呈綾縺兪. |
| 謖・ｮ夂ｧ呈焚騾ｲ繧 | `timeline.seek.plus-seconds` | `Partial` | `N/A` | `N/A` | `N/A` | Direct API fallback exists in executor, but no confirmed command. |
| 謖・ｮ夂ｧ呈焚謌ｻ繧・| `timeline.seek.minus-seconds` | `Partial` | `N/A` | `N/A` | `N/A` | Direct API fallback exists in executor, but no confirmed command. |
| 蜈磯ｭ縺ｸ遘ｻ蜍・| `timeline.go-start` | `Command` | `Confirmed` | `蜍慕判縺ｮ蜈磯ｭ縺ｫ遘ｻ蜍描 | `N/A` |  |
| 譛ｫ蟆ｾ縺ｸ遘ｻ蜍・| `timeline.go-end` | `Command` | `Confirmed` | `蜍慕判縺ｮ譛ｫ蟆ｾ縺ｫ遘ｻ蜍描 | `N/A` |  |
| 谺｡縺ｮ繧｢繧､繝・Β縺ｸ遘ｻ蜍・| `timeline.next-item` | `Partial` | `Fallback` | `N/A` | `谺｡縺ｮ邱ｨ髮・せ縺ｸ遘ｻ蜍描 | Fallback command candidate only. |
| 蜑阪・繧｢繧､繝・Β縺ｸ遘ｻ蜍・| `timeline.prev-item` | `Partial` | `Fallback` | `N/A` | `蜑阪・邱ｨ髮・せ縺ｸ遘ｻ蜍描 | Fallback command candidate only. |
| 驕ｸ謚槭い繧､繝・Β縺ｮ髢句ｧ倶ｽ咲ｽｮ縺ｸ遘ｻ蜍・| `timeline.selection-start` | `Partial` | `Fallback` | `N/A` | `驕ｸ謚樔ｸｭ縺ｮ繧｢繧､繝・Β縺ｮ蟾ｦ縺ｮ繧｢繧､繝・Β繧帝∈謚杼 | Fallback command candidate only. |
| 驕ｸ謚槭い繧､繝・Β縺ｮ邨ゆｺ・ｽ咲ｽｮ縺ｸ遘ｻ蜍・| `timeline.selection-end` | `Partial` | `Fallback` | `N/A` | `驕ｸ謚樔ｸｭ縺ｮ繧｢繧､繝・Β縺ｮ蜿ｳ縺ｮ繧｢繧､繝・Β繧帝∈謚杼 | Fallback command candidate only. |
| 繧ｿ繧､繝繝ｩ繧､繝ｳ諡｡螟ｧ | `timeline.zoom-in` | `Command` | `Confirmed` | `繧ｿ繧､繝繝ｩ繧､繝ｳ繧呈僑螟ｧ` | `N/A` |  |
| 繧ｿ繧､繝繝ｩ繧､繝ｳ邵ｮ蟆・| `timeline.zoom-out` | `Command` | `Confirmed` | `繧ｿ繧､繝繝ｩ繧､繝ｳ繧堤ｸｮ蟆汁 | `N/A` |  |
| 繝ｬ繧､繝､繝ｼ荳翫∈遘ｻ蜍・| `timeline.layer-up` | `Partial` | `Fallback` | `N/A` | `荳翫・繝ｬ繧､繝､繝ｼ縺ｸ遘ｻ蜍描, `荳翫Ξ繧､繝､繝ｼ縺ｫ遘ｻ蜍描 | Fallback command candidate only. |
| 繝ｬ繧､繝､繝ｼ荳九∈遘ｻ蜍・| `timeline.layer-down` | `Partial` | `Fallback` | `N/A` | `荳九・繝ｬ繧､繝､繝ｼ縺ｸ遘ｻ蜍描, `荳九Ξ繧､繝､繝ｼ縺ｫ遘ｻ蜍描 | Fallback command candidate only. |

## Item

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| 蜑企勁 | `item.delete` | `Command` | `Confirmed` | `蜑企勁` | `N/A` |  |
| 隍・｣ｽ | `item.duplicate` | `Partial` | `Fallback` | `N/A` | `隍・｣ｽ` | Executor tries copy then paste when direct duplicate is unavailable. |
| 繧ｳ繝斐・ | `item.copy` | `Command` | `Confirmed` | `繧ｳ繝斐・` | `N/A` |  |
| 雋ｼ繧贋ｻ倥￠ | `item.paste` | `Command` | `Confirmed` | `雋ｼ繧贋ｻ倥￠` | `N/A` |  |
| 蛻・牡 | `item.split` | `Partial` | `Fallback` | `N/A` | `繧ｫ繝ｼ繧ｽ繝ｫ菴咲ｽｮ縺ｮ繧｢繧､繝・Β繧貞・蜑ｲ`, `繧ｫ繝ｼ繧ｽ繝ｫ菴咲ｽｮ縺ｧ蛻・牡` | Fallback command candidate only. |
| 蜑肴婿縺ｸ遘ｻ蜍・| `item.move-front` | `Partial` | `Fallback` | `N/A` | `荳翫∈遘ｻ蜍描, `荳翫∈遘ｻ蜍・_W)` | Fallback command candidate only. |
| 蠕梧婿縺ｸ遘ｻ蜍・| `item.move-back` | `Partial` | `Fallback` | `N/A` | `荳九∈遘ｻ蜍描, `荳九∈遘ｻ蜍・_S)` | Fallback command candidate only. |
| 荳翫・繝ｬ繧､繝､繝ｼ縺ｸ遘ｻ蜍・| `item.layer-up` | `Partial` | `Fallback` | `N/A` | `荳翫・繝ｬ繧､繝､繝ｼ縺ｸ遘ｻ蜍描, `荳翫Ξ繧､繝､繝ｼ縺ｫ遘ｻ蜍描 | Fallback command candidate only. |
| 荳九・繝ｬ繧､繝､繝ｼ縺ｸ遘ｻ蜍・| `item.layer-down` | `Partial` | `Fallback` | `N/A` | `荳九・繝ｬ繧､繝､繝ｼ縺ｸ遘ｻ蜍描, `荳九Ξ繧､繝､繝ｼ縺ｫ遘ｻ蜍描 | Fallback command candidate only. |
| 譛牙柑 / 辟｡蜉ｹ蛻・ｊ譖ｿ縺・| `item.enable-toggle` | `Partial` | `Fallback` | `N/A` | `陦ｨ遉ｺ(_V)`, `繧｢繧､繝・Β繧定｡ｨ遉ｺ/髱櫁｡ｨ遉ｺ` | Fallback command candidate only. |
| 繝ｭ繝・け / 繝ｭ繝・け隗｣髯､ | `item.lock-toggle` | `Partial` | `Fallback` | `N/A` | `繝ｭ繝・け`, `繝ｭ繝・け隗｣髯､` | Fallback command candidate only. |
| 髟ｷ縺輔ｒ莨ｸ縺ｰ縺・| `item.length-extend` | `Partial` | `Fallback` | `N/A` | `繧｢繧､繝・Β縺ｮ髟ｷ縺輔ｒ螟画峩` | Fallback command candidate only. |
| 髟ｷ縺輔ｒ邵ｮ繧√ｋ | `item.length-shrink` | `Partial` | `Fallback` | `N/A` | `繧｢繧､繝・Β縺ｮ髟ｷ縺輔ｒ螟画峩` | Fallback command candidate only. |

## Item Parameter

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| 繧｢繧､繝・Β繝代Λ繝｡繝ｼ繧ｿ繝ｼ繧定ｪｿ謨ｴ | `item.parameter.adjust` | `Partial` | `N/A` | `N/A` | `N/A` | Uses reflection over selected item properties. `TextItem` confirmed members include `X`, `Y`, `Zoom`, `Opacity`, `Rotation`, `PlaybackRate`, `Layer`, `Frame`, `Length`. `EndFrame` is handled as `Frame + Length`. |

### Item parameter mapping notes

- `Scale` maps to `Zoom`
- `Speed` maps to `PlaybackRate`
- `StartFrame` maps to `Frame`
- `EndFrame` maps to `Length` by adjusting `Length` relative to `Frame`
- `X / Y / Zoom / Opacity / Rotation` are `Animation`-typed on `TextItem`, so safe reflection updates are required
- If a property cannot be updated safely, the executor should return `Partial`

## Shortcut

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| 繧ｷ繝ｧ繝ｼ繝医き繝・ヨ繧ｭ繝ｼ繧帝∽ｿ｡ | `shortcut.send` | `Shortcut` | `N/A` | `N/A` | `N/A` | Sends key taps, key down/up, or sequences through the shortcut sender. |

## Template

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| YMMT隱ｭ縺ｿ霎ｼ縺ｿ | `template.load` | `DirectApi` | `N/A` | `N/A` | `N/A` | Direct API action. |

## Diagnostics

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| YMM command 荳隕ｧ繝ｭ繧ｰ蜃ｺ蜉・| `diagnostics.command-list` | `DirectApi` | `N/A` | `N/A` | `N/A` | Logs the command binding list for environment verification. |
| 驕ｸ謚槭い繧､繝・Β蝙句錐繝ｭ繧ｰ蜃ｺ蜉・| `diagnostics.selected-item-type` | `DirectApi` | `N/A` | `N/A` | `N/A` | Logs the selected item type name. |
| 驕ｸ謚槭い繧､繝・Β public property 荳隕ｧ繝ｭ繧ｰ蜃ｺ蜉・| `diagnostics.selected-item-properties` | `DirectApi` | `N/A` | `N/A` | `N/A` | Logs the selected item public properties. |
| 迴ｾ蝨ｨ縺ｮ繧ｿ繧､繝繝ｩ繧､繝ｳ菴咲ｽｮ繝ｭ繧ｰ蜃ｺ蜉・| `diagnostics.timeline-position` | `DirectApi` | `N/A` | `N/A` | `N/A` | Logs the current timeline position. |
| YMM4 蜑埼擇迥ｶ諷九Ο繧ｰ蜃ｺ蜉・| `diagnostics.foreground-state` | `DirectApi` | `N/A` | `N/A` | `N/A` | Logs whether YMM4 is foreground. |

## Other

| Action | ActionId | ImplementationKind | CommandStatus | Confirmed Command | Fallback Command | Notes |
|---|---|---|---|---|---|---|
| 繝・せ繝医う繝吶Φ繝・| `other.test-event` | `DirectApi` | `N/A` | `N/A` | `N/A` | Internal test event used by legacy compatibility. |
| 総合動作検証ウィザード | `other.run-full-action-test` | `DirectApi` | `N/A` | `N/A` | `N/A` | Opens the full action test wizard for manual verification. |
| A | `other.key-a` | `Shortcut` | `N/A` | `N/A` | `N/A` | Sends the `A` key. |
| Space | `other.space` | `Shortcut` | `N/A` | `N/A` | `N/A` | Sends the `Space` key. |

## Notes for maintainers

- `ImplementationKind` describes the code path used to execute the action.
- `CommandStatus` describes the command-catalog confidence level.
- A `Partial` action can still have a fallback command candidate.
- `timeline.toggle-play` is intentionally `Partial` because the action definition is not treated as a confirmed command mapping even though it has a fallback command candidate.
- If `ActionCatalog` changes, update this document and the corresponding tests together.

## 実機確認メモ

- `Command` は YMM4 の command binding を直接呼ぶ実装です。
- `DirectApi` は plugin からの直接 API / 反射実装です。
- `Shortcut` は SendInput 系でキーを送る実装です。
- `Partial` は command fallback や環境依存のため、完全保証ではありません。
- `timeline.play` / `timeline.stop` / `timeline.go-start` / `timeline.go-end` / `timeline.zoom-in` / `timeline.zoom-out` / `item.copy` / `item.paste` / `item.delete` は YMM4 v4.53.0.5 Lite で確認済みの command 候補を優先します。
- `timeline.toggle-play` は command 候補は確認済みですが、実装は Partial のままです。YMM4 の状態や CanExecute に依存するためです。
- `item.duplicate` は `コピー -> 貼り付け` の fallback です。
- `Scale -> Zoom` / `Speed -> PlaybackRate` / `StartFrame -> Frame` / `EndFrame -> Length` は TextItem で確認した property 名を使います。
- `X / Y / Zoom / Opacity / Rotation` は `Animation` 型のため、安全に更新できる範囲だけを反映します。
- Diagnostics 系は総合動作検証の対象外です。実機確認や前面状態の確認に使います。
