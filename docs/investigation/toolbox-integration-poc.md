# ToolBox 連携の互換性と移行判断

## 2026-12-25 の統合範囲

指定基準の 651c2ed とシーク修正版 f5d6567 は、ローカル改変版 ToolBox v3 の公開サービスを前提にする。R1 の f0b09db は別系統であり、公式 v4 の一覧・保存に対応するが、実編集を拒否する。今回の候補は、確認済みの改変版に限りサービス経路を維持する。v4 の一覧から実行権限を推定しない。

| ロード済みの ToolBox | 一覧・保存 | テスト実行・UI・物理入力 |
|---|---|---|
| 改変版 3.0.0+d5505ece83a1bffd5def267badf247acc5f15c4d、下記のモジュール | 専用サービスの GetCommands | 対象を確認して TryExecute を最大1回呼ぶ。編集操作になり得る |
| 公式 4.0.0+e8ee27a444dd9bd47eb281937bec3655cdb42654 | R1 の ToolBoxBridge による一覧 | R1 と同じく拒否 |
| その他の版、未導入、複数ロード、UI スレッド外 | 新規一覧なし。保存済み ID・表示名・パラメーターは保持 | 拒否 |

### 識別と実行

- 検証対象の v3 DLL は AssemblyVersion 3.0.0.0、MVID b848b67c-2ef9-4e19-876e-82e514423508、参照時の SHA-256 は 958C310F121D95305E8C9728F4A88DB3325669383C95A21C0EE946E679DD1869。ロード済みの一意なアセンブリの名前・両版・MVID・公開サービス型を照合する。これは API 互換性の判定であり、署名や発行者の認証は行わない。ToolBox DLL は配布物に含めず、読み込みも強制しない。
- 当該 DLL のメタデータと IL で、ToolBoxCommandService.Default のコンテキスト取得元が ToolBoxViewModel.Instance であることを確認した。実行時は、公開インターフェイス IToolBoxContext.Timeline と現在の KeyboardAction.TimelineInstance の参照一致を必須とする。対象が不明な場合は拒否する。パネルがない場合や最前面の YMM4 のタイムラインが異なる場合も拒否する。
- 前面プロセス、UI スレッド、終了状態、世代、再入、一覧上の ID 一意性を確認する。物理入力では接続と入力時刻も検査する。一覧が隠すアドオン同士の ID 競合や、サービス内部での編集完了までは確認できない。機能の拡張や別ビルドへの許可は、対象選択・失敗時の挙動を再確認してから判断する。
- 実行は専用サービスにのみ委ねる。Commands 辞書の直接実行や表示名による代替動作は行わない。CannotExecute は Skipped とし、成功数に加算しない。実行失敗・結果不明時に別経路で再試行しない。

### 更新時の扱い

変更前に DLL 一式と settings ディレクトリを別途保全する。ToolBox 設定は UI・実機 UID ごとの保存場所を維持し、ActionId に格納したコマンド名と、旧形式 toolbox.command / CommandName=… の両方を読み取る。R1 のカテゴリ表示名「ToolBox（割り当てのみ）」も読み取れる。既存の操作をツール未導入時に別の同名操作へ置換しない。旧形式では v3 と v4 で ID が衝突するため、既存割り当ては保持し、実行時は [v3] メニューで選び直した v3: 接頭辞のある ID だけを有効にする。

改変版 v3 と公式 v4 の入れ替えは本更新の対象外。v3 利用者が公式 v4 に変更すると割り当ては残るが実行は止まる。既存の ToolBox を自動更新・置換しない。v3 のまま使う場合は隔離環境で保存済み割り当てを確認し、複製した試験用タイムラインだけでテスト実行する。v4 の一覧や模擬サービスの試験成功から v3 の実編集成功は判断できない。

## 旧 PoC 調査記録

以下は 651c2ed 当時の調査記録。辞書参照を含む旧案とサービス案が混在する。現在の候補の判定基準は上記を参照。

### ToolBoxPlugin v3 command integration PoC

### Public command service follow-up

A local ToolBoxPlugin branch now provides `IToolBoxCommandService` through
`ToolBoxCommandService.Default`. YMMKeyboard resolves that public service dynamically
and calls `GetCommands()` / `TryExecute(string)`. It no longer reflects
`ToolBoxViewModel.Instance.Commands` or performs WPF dispatcher marshaling itself.

The ToolBox-owned service is available for the plugin lifetime. Context-independent
commands can therefore execute before a ToolBox panel is created and after it is
closed. Commands that require the panel-backed `IToolBoxContext` return
`ContextUnavailable` when no such context exists. Existing `ActionCategory=ToolBox`,
`ActionId=CommandName`, and the legacy `toolbox.command` parameter format remain
unchanged. ToolBox absence still affects only the optional integration.

This remains a local API candidate until the ToolBoxPlugin author accepts it. Real YMM4,
panel lifecycle, and physical keyboard behavior have not yet been verified.

### Scope and source revision

The investigation used `Dolphin-kun/ToolBoxPlugin` commit
`3a18c174f1e82f1b6dc9f0201daae1e00eacd416` from branch `v3.0.0`.

The repository tag named `v3.0.0` points to `36b9eefdd1dddfb7d11cd7207df835af0703ff40`,
the same commit as tag `v2.0.0`. The v3 API described below exists on the `v3.0.0`
branch, so release packaging should be verified with the author before relying on it.

### Command catalog and execution route

`ItemCatalog.GetDraggableItems()` returns built-in `DraggableItem` instances plus
items supplied by `AddonLoader`. `CommandCatalog.GetEntries()` enumerates each
item's `GetCommandDefinitions()`, excludes definitions requiring an item parameter,
deduplicates `ToolItemCommandDefinition.Name`, and exposes that name as
`CommandCatalogEntry.CommandName`.

When a `ToolBoxViewModel` is constructed, `RegisterCommands` wraps each definition's
`CanExecute(IToolBoxContext, object?)` and `Execute(IToolBoxContext, object?)` delegates
in an `ActionCommand`, then stores it in the public `Commands` dictionary under the
definition name. `ToolBoxViewModel` itself is the `IToolBoxContext` implementation.

Both built-in consumers use the same dictionary:

- Macro: `ToolBoxViewModel.Instance?.Commands.GetValueOrDefault(commandName)`, then
  `CanExecute(null)` and `Execute(null)`.
- Radial launcher: resolves catalog metadata, then looks up the same command in
  `ToolBoxViewModel.Instance.Commands` and invokes it.

Therefore the complete current route is:

`CommandName -> ToolBoxViewModel.Instance.Commands -> ActionCommand ->`
`ToolItemCommandDefinition.CanExecute/Execute -> built-in or addon command logic`.

### Public API assessment

`IToolBoxAddon`, `IToolBoxContext`, `DraggableItem`, `ToolItemCommandDefinition`,
`ItemCatalog`, `CommandCatalog`, `ToolBoxViewModel`, `ToolBoxViewModel.Instance`, and
`ToolBoxViewModel.Commands` are public in the inspected source. No DI service,
executor interface, or public `TryExecuteCommand`-style API was found.

An addon can add commands by returning `DraggableItem` definitions, but
`IToolBoxAddon` receives no context or command executor. It can call existing commands
only by reaching through the public static `ToolBoxViewModel.Instance` and its public
dictionary, which couples it to a concrete ViewModel and an initialized ToolBox panel.

The public dictionary is enough for a no-modification PoC, but it is not an explicit,
stable integration contract. It also cannot execute item-parameter commands such as
`RunMacroItemCommand` by CommandName alone because those require a particular
`ToolItemSettings` instance as the command parameter.

### YMMKeyboard PoC boundary

The `toolbox.command` action uses only loaded assemblies and public reflection:

- It does not reference or proactively load `ToolBox.dll`.
- If ToolBoxPlugin is absent, only the ToolBox action returns `PluginUnavailable`.
- If no ToolBox panel has created a `ToolBoxViewModel`, it returns `ContextUnavailable`.
- Missing command, `CanExecute == false`, and execution exceptions remain distinct.
- `CanExecute` and `Execute` are invoked synchronously through the WPF dispatcher.
- No private member is reflected and no ToolBox source is copied.

This isolation is required because a normal compile-time reference would make
YMMKeyboard's load behavior depend on ToolBox assembly resolution. The PoC is marked
`UnsafeInternal` because public visibility alone does not make the concrete ViewModel
shape a supported external API.

### Recommended ToolBoxPlugin API

A production integration should request a small public service owned by ToolBoxPlugin,
for example:

```csharp
public interface IToolBoxCommandService
{
    IReadOnlyList<CommandCatalogEntry> GetCommands();
    ToolBoxCommandResult TryExecute(string commandName, object? parameter = null);
}
```

The service should own current-context selection and UI-thread dispatch, distinguish
not found / cannot execute / execution failure, and expose a stable discovery mechanism
for other YMM4 plugins or ToolBox addons. A static accessor may fit the current plugin
better than introducing DI, provided it returns `null` until initialized and is cleared
on disposal. The result should not expose the concrete `ToolBoxViewModel`.

Macro execution needs a separate stable identity for a placed macro instance (or an
explicit parameter contract); `RunMacroItemCommand` cannot safely be invoked by its
definition name alone.

### YMMKeyboard UI integration

The existing `KeyboardMappingWindow` remains the only mapping editor. Its existing
category and action combo boxes now obtain ToolBox choices through
`ActionCatalog.GetDefinitions(ActionCategory.ToolBox)`. The action catalog delegates
ToolBox discovery to `Integration/ToolBox/ToolBoxCommandCatalog`; the window never
reflects ToolBox types itself.

`ToolBoxCommandCatalog` reads the public `CommandCatalog.GetEntries()` result from an
already loaded `ToolBox` assembly and maps each entry to the YMMKeyboard-owned
`ToolBoxCommandInfo` DTO:

- `CommandName` is the persisted `ButtonConfig.ActionId`.
- `GroupName / DisplayName` is used as the action combo display text.
- `IsAvailable` distinguishes discovered entries from saved placeholders.

No new settings schema is used. UI-keyboard and UID-specific mappings continue to use
the existing `UiButtonConfigs`, `UiComboButtonConfigs`, `DeviceButtonConfigs`, and
`DeviceComboButtonConfigs` stores. A saved ToolBox command is not normalized away when
ToolBoxPlugin is missing. If the command is no longer in the current catalog, the UI
adds an unavailable placeholder for its existing CommandName rather than replacing it.

The mapping window's existing test button now sends the complete edited `ButtonConfig`
to `MappingConverter.ExecuteConfiguredAction`. It therefore preserves ActionCategory
and ActionId instead of reconstructing execution from the display name. UI test and
physical-key execution converge at `ActionExecutorRegistry` and use the same
`ToolBoxActionExecutor`.

The existing status text reports the returned action status and message. This makes
plugin-not-loaded, ToolBox-context-not-created, command-not-found, cannot-execute, and
execution-failure outcomes observable without adding a ToolBox-specific notification
system.

If the YMMKeyboard UI is removed later, `ActionExecutorRegistry`,
`ToolBoxActionExecutor`, `ToolBoxCommandCatalog`, `ToolBoxCommandExecutor`, and the
physical-key mapping path remain independent. When an official ToolBox command API is
available, only the implementations under `Integration/ToolBox` need replacement;
the UI, settings, mapping, and executor registry contracts can remain unchanged.
