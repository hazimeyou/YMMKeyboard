# YMMKeyboardPlugin

YMMKeyboardPlugin は、YMMKeyboard の入力を YMM4 の操作へ割り当てるプラグインです。

## できること

- UI キーボードと実機 UID ごとの割り当て
- 単独キー / 複数キー組み合わせの割り当て
- タイムライン操作
- アイテム操作
- アイテムパラメーターの増減
- ショートカットキー送信
- `.ymmt` 読み込みとテンプレート配置
- runtime ログの有効 / 無効切り替え

## 設定ファイル

設定はプラグイン DLL と同じフォルダーの `settings/YMMKeyboardSettings.json` に保存されます。

- 既存設定はそのまま読み込みます
- 新しい形式は `SettingsVersion: 2` を使います
- 保存は UTF-8 です

## 操作カテゴリ

詳細は [action-list.md](../../../docs/action-list.md) を参照してください。

## 実装メモ

- 既存の `ActionName` と `Parameter` は互換性のため残しています
- 新しい割り当ては `ActionCategory` と `ActionId` を併用します
- 直接 API が難しいものは、コマンド探索やショートカット送信へフォールバックします
- アイテム操作とアイテムパラメーター操作は、YMM4 側 API の有無に合わせて部分対応です
- 一部の操作は、`Diagnostics` action で環境確認してから調整する必要があります

## 起動

通常は YMM4 のプラグイン導入後に自動で読み込まれます。
設定画面から割り当てウィンドウを開いて、カテゴリと動作を選んで保存してください。
