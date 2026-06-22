# YMMKeyboardPlugin Maintenance Investigation

## Summary

`YMMKeyboardPlugin` は、接続・入力解析・設定保存・YMM 操作・ログ/診断が少数の中心クラスに集まりやすい構成になっている。現時点でも動作は成立しており、`dotnet build YMMKeyboardPlugin.slnx -c Debug` は成功した。

ただし、責務の重なりははっきりある。特に `Keymacro`、`HidKeyboardLink`、`YMMKeyboardSettings`、`MappingConverter`、`PluginLogger` / `YMMKeyboardLogger` / `InputDiagnostics` の境界は薄く、将来のログ正式導入や入力パイプライン整理を考えると、段階的な分離余地が大きい。

この調査では、以下のことは確認したが、変更はしていない。

- HID プロトコル
- Legacy COM fallback
- YMM 操作仕様
- 設定値や保存形式
- UI 挙動

## Current Plugin Structure

主な構成は次の通り。

- `Plugin/` - プラグイン入口
  - [`MyToolPlugin.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Plugin/MyToolPlugin.cs)
- `Key/` - 接続モード、入力イベント、`Keymacro`
  - [`Keymacro.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/Keymacro.cs)
  - [`KeyEvent.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/KeyEvent.cs)
  - [`ConnectionMode.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/ConnectionMode.cs)
  - [`IKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/IKeyboardLink.cs)
- `Hid/` - HID 検出・読み取り・パース
  - [`HidKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidKeyboardLink.cs)
  - [`HidDeviceProbe.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidDeviceProbe.cs)
- `SerialKeyboard/` - Legacy COM / Serial 読み取り
  - [`SerialKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/SerialKeyboard/SerialKeyboardLink.cs)
  - [`SerialUidFinder.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/SerialKeyboard/SerialUidFinder.cs)
- `Mapping/` - 入力名正規化、YMM 操作ディスパッチ、YMMT 読み込み
  - [`MappingConverter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Mapping/MappingConverter.cs)
  - [`YmmtCatalogLoader.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Mapping/YmmtCatalogLoader.cs)
- `Actions/` - YMM へ対する実操作
  - [`KeyboardAction.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/KeyboardAction.cs)
  - [`WindowsInputSender.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/WindowsInputSender.cs)
  - [`LoadYmmtCatalogAction.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/LoadYmmtCatalogAction.cs)
  - [`TestEvent.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/TestEvent.cs)
- `Settings/` - 設定の保持・正規化・保存
  - [`YMMKeyboardSettings.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Settings/YMMKeyboardSettings.cs)
- `Views/` - 設定 UI / マッピング UI
  - [`YMMKeyboardSettingsPanel.xaml.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Views/YMMKeyboardSettingsPanel.xaml.cs)
  - [`KeyboardMappingWindow.xaml.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Views/KeyboardMappingWindow.xaml.cs)
  - [`KeyboardView.xaml.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Views/KeyboardView.xaml.cs)
- `Logging/` - ログ出力基盤
  - [`PluginLogger.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Logging/PluginLogger.cs)
  - [`YMMKeyboardLogger.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Logging/YMMKeyboardLogger.cs)
  - [`LogFileWriter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Logging/LogFileWriter.cs)
- `Diagnostics/` - 入力診断・接続診断
  - [`InputDiagnostics.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/InputDiagnostics.cs)
  - [`InputDiagnosticWriter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/InputDiagnosticWriter.cs)
  - [`PluginConnectionDiagnosticCollector.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/PluginConnectionDiagnosticCollector.cs)
  - [`PluginConnectionDiagnosticWriter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/PluginConnectionDiagnosticWriter.cs)

`YMMKeyboardPlugin.csproj` は `HidSharp` と `System.IO.Ports` を参照し、ビルド後に YMM4 側の `user/plugin` 配下へ DLL をコピーする構成になっている。

## Main Responsibilities

### Entry Point

[`MyToolPlugin.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Plugin/MyToolPlugin.cs) のコンストラクタで、プラグイン初期化とログ初期化が始まる。

- `PluginLogger.ResetOnStartup()` で当日ログを消す
- `Keymacro.Initialize()` で接続・入力処理を立ち上げる
- 失敗時は `MessageBox.Show` でユーザーに通知する

### Connection Lifecycle

[`Keymacro.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/Keymacro.cs) が接続管理の中心になっている。

- HID primary link の開始
- Legacy COM port の開始 / 停止
- `ConnectionRequested` / `DisconnectionRequested` / `SettingsLoaded` のイベント購読
- デバイス検出後の UID 登録
- 接続診断の出力

### Input Parsing and Dispatch

- HID の raw report は [`HidKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidKeyboardLink.cs) で解析される
- Serial の line input は [`SerialKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/SerialKeyboard/SerialKeyboardLink.cs) で解析される
- 正規化された `KeyEvent` を [`Keymacro.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/Keymacro.cs) が受ける
- 実際の YMM 操作は [`MappingConverter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Mapping/MappingConverter.cs) を経由して [`KeyboardAction.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/KeyboardAction.cs)、[`LoadYmmtCatalogAction.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/LoadYmmtCatalogAction.cs)、[`WindowsInputSender.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Actions/WindowsInputSender.cs) へ流れる

### Settings and UI

[`YMMKeyboardSettings.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Settings/YMMKeyboardSettings.cs) が設定の保存先・デフォルト・正規化・通知をまとめている。

[`YMMKeyboardSettingsPanel.xaml.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Views/YMMKeyboardSettingsPanel.xaml.cs) と [`KeyboardMappingWindow.xaml.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Views/KeyboardMappingWindow.xaml.cs) は、設定編集と保存を直接呼び出している。

## Input Flow

現在の入力フローは大まかに次の通り。

```text
Raw HID / Serial input
  ↓
KeyEvent
  ↓
Keymacro
  ↓
MappingConverter
  ↓
YmmCommand / WindowsInputSender / LoadYmmtCatalogAction / KeyboardAction
  ↓
Dispatch
```

### HID Path

[`HidKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidKeyboardLink.cs) が HID デバイスを列挙し、候補をスコアリングして、`ReadDeviceLoop` で report を読んでいる。

- ASCII 候補抽出
- `YMMK:` / `SW_` / `MATRIX:` 形式の正規表現パース
- `KeyEvent` 生成
- `DeviceDetected` / `KeyEventReceived` イベント発火

### Serial Path

[`SerialKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/SerialKeyboard/SerialKeyboardLink.cs) が COM ポートを開き、`ReadLine()` した文字列を正規化してから正規表現で解析する。

- ANSI escape / control character 除去
- `uid:state:SW_xx` またはロータリー形式の認識
- `KeyEvent` 生成
- `DeviceDetected` / `KeyEventReceived` イベント発火

### Keymacro Path

[`Keymacro.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/Keymacro.cs) では以下を行う。

- `InputDiagnostics.RecordInputReceived`
- `SwitchLayout.TryGetSwitchName`
- ロータリー入力なら `RotarySensitivity` に応じて蓄積
- 単キーなら 35ms 遅延で single action を予約
- 複数キーなら combo 判定して即時ディスパッチ

### Mapping Path

[`MappingConverter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Mapping/MappingConverter.cs) で action 名を正規化し、以下へ振り分ける。

- `テストイベント`
- `シークバーを進める` / `シークバーを戻す`
- `YMMT読み込み`
- `A`
- `Space`
- 何も割り当てがない場合は skip

`InputDiagnostics` はここで mapping / dispatch の各段階を記録する。

## HID Handling

HID 周辺は `Hid/` にまとまっているが、責務はまだ広い。

- [`HidDeviceProbe.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidDeviceProbe.cs)
  - HID 列挙の安全なラッパー
  - 取得失敗の診断収集
- [`HidKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidKeyboardLink.cs)
  - 候補選択
  - 接続ループ
  - 読み取りループ
  - report パース
  - raw report の断片ログ
  - runtime summary 生成

`HidKeyboardLink` は特に重い。接続・選別・状態管理・診断・ログ・パースが 1 クラスに混ざっている。

## Legacy COM / Serial Handling

Legacy COM は [`SerialKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/SerialKeyboard/SerialKeyboardLink.cs) と [`Keymacro.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Key/Keymacro.cs) が中心。

- `ConnectionMode.Com` のときに serial path が優先される
- `Keymacro.ConnectPort` が COM 接続の作成とイベント購読を持つ
- `SerialKeyboardLink` は受信・正規化・パース・イベント発火を担当する

確認できた点:

- HID と Serial で regex がほぼ重複している
- rotary の switch id 正規化も両方にある
- `Debug.WriteLine` と `PluginLogger` が混在している
- serial 側は `verboseSerialLog` という環境変数ゲートを持つ

## YMM Dispatch Handling

[`MappingConverter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Mapping/MappingConverter.cs) がディスパッチの中心で、`Keymacro` の入力判定結果を YMM 操作へ変換する。

`KeyboardAction.cs` は reflection ベースで YMM の seek command を探し、既存 API の変化に追従する作りになっている。

`LoadYmmtCatalogAction.cs` は `.ymmt` の import / template 実行 / timeline 反映まで持っており、YMM API 依存が強い。ここは仕様変更禁止のまま、境界を読むだけに留めるべき箇所。

`WindowsInputSender.cs` は Win32 `SendInput` の薄いラッパーで、失敗理由を `LastFailureDetail` に残す。

## Settings Handling

[`YMMKeyboardSettings.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Settings/YMMKeyboardSettings.cs) に以下が集約されている。

- `PortName`
- `ConnectionMode`
- HID フィルタ
- `StartupPortNames`
- `KnownDeviceUids`
- `RotarySensitivity`
- `RuntimeLoggingEnabled`
- UI / device ごとの `ButtonConfig`

保存は plugin directory 内の JSON で、`SaveToPluginDirectory()` は temp file + replace を使っている。読み込み失敗 / 保存失敗は `Debug.WriteLine`、`PluginLogger.Error`、`YMMKeyboardLogger.Exception`、`MessageBox.Show` に分かれている。

気になった点:

- 設定クラスが「設定データ」「既定値」「正規化」「永続化」「通知」まで持っている
- UI から設定変更メソッドを直接呼ぶため、UI と保存処理が密接
- default 値が複数箇所にある
- `ConnectionMode.Auto` は enum にあるが、現状コード上の利用が見当たらない

## Logging / Diagnostics Current State

現状のログ/診断は複数系統に分かれている。

### `PluginLogger`

[`PluginLogger.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Logging/PluginLogger.cs) は、プラグイン全体のファイルログ基盤に近い。

- 日付単位の `YMMKeyboardPlugin_YYYYMMDD.log`
- 診断用ディレクトリ `YMMKeyboard/_diagnostics`
- `ResetOnStartup()` で当日ログを削除
- `Debug.WriteLine` とファイル出力の両方を行う

### `YMMKeyboardLogger`

[`YMMKeyboardLogger.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Logging/YMMKeyboardLogger.cs) は runtime logging のゲート付きログ。

- `YMMKeyboardSettings.IsRuntimeLoggingEnabled` が有効時のみ書く
- `ymmkeyboard-YYYYMMDD.log` を出力
- `OpenLogFolder()` と `ClearRuntimeLogs()` を持つ

### `InputDiagnostics`

[`InputDiagnostics.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/InputDiagnostics.cs) は、入力の段階記録と JSON レポート出力を行う。

- input received
- filtered
- mapped
- macro resolved
- dispatch prepared / skipped / executed / failed
- rotary accumulated / filtered / dispatched / ignored

このクラスはイベント記録と runtime log の両方を担う。

### その他

- [`HidKeyboardLink.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Hid/HidKeyboardLink.cs) は `hid_runtime_summary.txt` を直接書く
- [`InputDiagnosticWriter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/InputDiagnosticWriter.cs) は `tmp/input-diagnostics` 配下に JSON を出力する
- [`PluginConnectionDiagnosticWriter.cs`](../../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/PluginConnectionDiagnosticWriter.cs) は `tmp/plugin-diagnostics` 配下に JSON を出力する
- `Console.WriteLine` は plugin ソースでは見当たらなかった

### ログ機能追加に向けた見立て

将来の正式ログは、`Logging/` に集約しておくのが自然。

想定しやすい形は以下。

```text
Logging/
  IPluginLogger.cs
  NullPluginLogger.cs
  FilePluginLogger.cs
  PluginLogOptions.cs
```

ただし現状は、`PluginLogger` と `YMMKeyboardLogger` と `InputDiagnostics` の役割が部分的に重なっているため、まず境界整理が必要。

## Maintainability Issues

- 1 クラスに複数責務が入っている
  - `Keymacro` は接続管理、入力判定、ロータリー蓄積、診断、dispatch を抱える
  - `HidKeyboardLink` は接続、選別、読み取り、パース、診断を抱える
  - `YMMKeyboardSettings` は設定 DTO、永続化、正規化、イベント通知を抱える
- UI と保存が密結合
  - UI のイベントから `settings.Update...()` を直接呼んでいる
- 診断/ログ API が分散
  - `PluginLogger`
  - `YMMKeyboardLogger`
  - `InputDiagnostics`
  - 直接 `Debug.WriteLine`
  - 直接 `MessageBox.Show`
- HID / Serial のパーサが似ている
  - regex と rotary 変換の重複がある
- 仕様の入り口が複数ある
  - UI
  - HID
  - Legacy COM
  - template load

## Refactoring Candidates

Phase 1 の候補:

- `Keymacro` から「接続管理」と「入力処理」を切り分ける
- `HidKeyboardLink` から「選別」と「読み取り」と「パース」を分ける
- `YMMKeyboardSettings` の保存/正規化/通知を整理する

Phase 2 の候補:

- `Logging/` を正式な抽象に寄せる
- runtime logging の有無にかかわらず出すログを分離する

Phase 3 の候補:

- HID / Serial の入力解析を共通インターフェース化する
- `KeyEvent` の前段に raw frame / raw line を置けるようにする

Phase 4 の候補:

- 設定値の既定値を 1 か所に集約する
- UI 保存処理を settings service 経由にする

Phase 5 の候補:

- 解析、正規化、mapping、設定永続化、ログ有効/無効の単体テストを追加する

## Logging Feature Candidates

今後の正式ログ追加で考えやすい点。

- ログ有効/無効の設定は `YMMKeyboardSettings` に置くのが自然
- 出力先は `AppData` 系か plugin-local `logs/` 系が妥当
- 無効時にファイルを作らないなら、`NullPluginLogger` を挟む構成が扱いやすい
- ユーザー向けメッセージとデバッグログは分離した方がよい
- 診断 JSON と通常ログは別ツリーに分けた方がよい

現状でも runtime logging は無効化できるが、`PluginLogger` 系のログは常に書かれるため、「完全無効」はまだない。

## Testability Candidates

実機や YMM4 本体なしでもテストしやすい候補。

- HID raw 文字列抽出
  - `HidKeyboardLink.ExtractAsciiCandidates`
  - `HidKeyboardLink.ParseReport`
- Serial line 正規化
  - `SerialKeyboardLink.NormalizeSerialLine`
- switch name / combination
  - `SwitchLayout.TryGetSwitchName`
  - `SwitchLayout.NormalizeCombination`
- action 名の正規化
  - `MappingConverter.NormalizeActionName`
- フレーム数の解釈
  - `MappingConverter.ParseFrameCount`
- YMMT 読み込み
  - `YmmtCatalogLoader.Load`
- 設定の正規化と保存
  - `YMMKeyboardSettings.NormalizeSettings`
  - `SaveToPluginDirectory()`
- runtime logging ゲート
  - `YMMKeyboardLogger.IsEnabled`

逆に、以下は実機や YMM4 依存が強い。

- `KeyboardAction` の reflection seek
- `LoadYmmtCatalogAction` の timeline 反映
- HID 実機列挙と open/read
- Serial ポート open/read

## Risks

- YMM4 API / plugin API 変更に弱い
  - `KeyboardAction` の reflection 前提が特に脆い
- 実機 HID なしでは検証しにくい
  - `HidKeyboardLink`
  - `HidDeviceProbe`
- Legacy COM fallback を壊す可能性がある
  - `Keymacro.ConnectPort`
  - `SerialKeyboardLink`
  - `ConnectionMode.Com`
- 設定ファイル互換性に影響しやすい
  - `YMMKeyboardSettings`
  - `PersistedSettings`
- 配布物に影響しやすい
  - `YMMKeyboardPlugin.csproj` の copy-to-YMM4
  - `PluginLogger` のファイル出力先
- ログ導入時に無効時のファイル生成を避ける必要がある

## Recommended Refactoring Phases

### Phase 1: 動作変更なしの責務分離

- `Keymacro` の責務を薄くする
- `HidKeyboardLink` のパース/接続/診断を分ける
- `YMMKeyboardSettings` の内部整理を進める

### Phase 2: ログ基盤追加

- `IPluginLogger` を導入する前提を作る
- runtime logging と開発者向けログを分離する
- 無効時はファイルを作らない構成へ寄せる

### Phase 3: 入力処理パイプライン整理

- raw input -> frame -> event -> mapping -> dispatch の境界を明示する
- HID / Serial の変換ロジックを共通化する

### Phase 4: 設定整理

- 設定項目の集約
- UI と保存の疎結合化
- デフォルト値の単一化

### Phase 5: テスト可能部分の単体テスト追加

- parser
- mapping
- settings normalize/save
- logger gate

## Do Not Change Yet

この調査段階では以下を変更しない。

- 実装リファクタリング
- ファイル削除
- ファイル移動
- 自動整形
- 依存パッケージ変更
- HID プロトコル変更
- Legacy COM fallback の削除
- YMM 操作仕様の変更
- UI 変更
- テスト追加
- ファームウェア変更
- master への直接コミット

