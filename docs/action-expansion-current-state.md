# YMMKeyboard 操作種類拡張 現状調査

調査対象:

- `ymm-plugin/src/YMMKeyboardPlugin/`
- `ymm-plugin/src/YMMKeyboardPlugin/Actions/`
- `ymm-plugin/src/YMMKeyboardPlugin/Mapping/`
- `ymm-plugin/src/YMMKeyboardPlugin/Settings/`
- `ymm-plugin/src/YMMKeyboardPlugin/Views/`
- `ymm-plugin/src/YMMKeyboardPlugin/Logging/`

## 1. 入力受信の入口

- `Keymacro` が HID / Serial の両系統を受け取る中核。
- `OnKeyEventReceived` で `KeyEvent` を受け、`SwitchLayout.TryGetSwitchName` でスイッチ名へ変換する。
- 単独キーは遅延ディスパッチ、複数キーは `pressedSwitches` と `consumedSwitches` で組み合わせ判定している。
- ロータリーは `RotarySensitivity` を使って閾値制御している。

参照:

- [`Keymacro.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Key/Keymacro.cs)
- [`KeyEvent.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Key/KeyEvent.cs)
- [`SwitchLayout.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Models/SwitchLayout.cs)

## 2. キー割り当てモデル

- 設定保存の中心は `YMMKeyboardSettings`。
- 現状の割り当ては `ButtonConfig` の `ActionName` と `Parameter` で表現している。
- 単独キー / 複数キーの両方で、UI 用とデバイス UID 用の保存領域が分かれている。
- 既知 UID は `KnownDeviceUids` で管理され、UID ごとに `DeviceButtonConfigs` / `DeviceComboButtonConfigs` を持つ。

参照:

- [`YMMKeyboardSettings.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Settings/YMMKeyboardSettings.cs)
- [`SwitchAssignmentItem.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Models/SwitchAssignmentItem.cs)

## 3. 操作実行処理

- `MappingConverter.ExecuteAction` が現在の分岐点。
- 実装済み操作は少数で、`TestEvent`、`シークバーを進める`、`シークバーを戻す`、`YMMT読み込み`、`A`、`Space` が中心。
- 実行先は `KeyboardAction`、`LoadYmmtCatalogAction`、`WindowsInputSender` に分散している。
- `KeyboardAction` は YMM4 のタイムライン参照を保持し、主に seek 系を reflection ベースで実行している。

参照:

- [`MappingConverter.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Mapping/MappingConverter.cs)
- [`KeyboardAction.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Actions/KeyboardAction.cs)
- [`LoadYmmtCatalogAction.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Actions/LoadYmmtCatalogAction.cs)
- [`WindowsInputSender.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Actions/WindowsInputSender.cs)

## 4. 設定保存形式

- 設定ファイルは `settings/YMMKeyboardSettings.json`。
- 保存は `PersistedSettings` へシリアライズし、テンポラリファイル経由で `File.Replace` / `File.Move` している。
- UTF-8 の `StreamWriter(new UTF8Encoding(false))` を使っており、BOM なし UTF-8 で保存している。
- 読み込み失敗時は例外を握ってログとメッセージ表示を行う。

参照:

- [`YMMKeyboardSettings.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Settings/YMMKeyboardSettings.cs)

## 5. 設定 UI

- メイン設定 UI は `YMMKeyboardSettingsPanel`。
- ここから HID フィルタ、ロータリー感度、ログ有効/無効、割り当てウィンドウを開く。
- 割り当て UI は `KeyboardMappingWindow`。
- 現状は「動作名 + パラメータ」の2項目中心で、カテゴリ選択や型付きパラメータ編集はない。
- 既存のテンプレート読み込みだけは、テンプレート名・タイムライン反映・レイヤーを専用 UI で扱っている。

参照:

- [`YMMKeyboardSettingsPanel.xaml.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Views/YMMKeyboardSettingsPanel.xaml.cs)
- [`KeyboardMappingWindow.xaml.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Views/KeyboardMappingWindow.xaml.cs)
- [`KeyboardView.xaml.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Views/KeyboardView.xaml.cs)

## 6. YMM4 操作部分

- タイムライン seek は `KeyboardAction` が reflection と command binding を併用している。
- `.ymmt` 読み込みとテンプレート展開は `LoadYmmtCatalogAction` が担当しており、YMM4 のアイテム型を reflection で扱っている。
- それ以外の操作は直接 API よりも、Win32 `SendInput` でのキー送信に依存している。

## 7. ログ機能

- `PluginLogger` がプラグイン内部ログの中心。
- `YMMKeyboardLogger` は runtime logging の有効/無効を `YMMKeyboardSettings.IsRuntimeLoggingEnabled` で制御している。
- `InputDiagnostics` が入力受信から dispatch までの診断イベントを記録する。

参照:

- [`PluginLogger.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Logging/PluginLogger.cs)
- [`YMMKeyboardLogger.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Logging/YMMKeyboardLogger.cs)
- [`InputDiagnostics.cs`](../ymm-plugin/src/YMMKeyboardPlugin/Diagnostics/InputDiagnostics.cs)

## 8. テスト構成

- 専用のテストプロジェクトは見当たらない。
- 少なくともリポジトリ内では `dotnet test` の対象は現時点で未確認。

## 9. ビルド方法

- ルートの `YMMKeyboardPlugin.slnx` から `ymm-plugin/src/YMMKeyboardPlugin/YMMKeyboardPlugin.csproj` をビルドする構成。
- `Directory.Build.props` で `YMM4DirPath` が `C:\Users\yu-za-hazimeyou\Desktop\YukkuriMovieMaker_v4_Lite\` に固定されている。
- 参照 DLL は `YukkuriMovieMaker.Plugin.dll` / `YukkuriMovieMaker.dll` / `YukkuriMovieMaker.Controls.dll`。
- ビルド成果物は `YMM4DirPath\user\plugin\YMMKeyboardPlugin\` にコピーされる。

参照:

- [`YMMKeyboardPlugin.slnx`](../YMMKeyboardPlugin.slnx)
- [`Directory.Build.props`](../Directory.Build.props)
- [`YMMKeyboardPlugin.csproj`](../ymm-plugin/src/YMMKeyboardPlugin/YMMKeyboardPlugin.csproj)

## 10. リリース成果物の作り方

- `dotnet build` 後、YMM4 側の `user/plugin/YMMKeyboardPlugin` に DLL と runtime 依存がコピーされる。
- 現状の `.ymme` パッケージ生成や配布手順は README で明文化が薄い。

## 11. 変更時の注意

- 既存設定の互換性は `ActionName` と `Parameter` を壊さないことが前提。
- `Keymacro` の単独キー遅延と複数キー合成は壊さない。
- `LoadYmmtCatalogAction` のテンプレート配置経路は維持する。
- ログ有効/無効の切り替えは `YMMKeyboardSettings` を経由して維持する。
