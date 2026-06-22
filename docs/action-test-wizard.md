# Action Test Wizard

`other.run-full-action-test` から起動する総合動作検証ウィザードです。

## 起動方法

1. YMM4 のプラグイン設定で `other.run-full-action-test` を任意のキーに割り当てます。
2. そのキーを押すと、総合動作検証ウィザードが開きます。

## 使い方

1. 画面上のシナリオ一覧から対象を選びます。
2. 事前準備を確認します。
3. `テスト開始` を押して、通常の Action 実行経路で対象 Action を実行します。
4. 実行後に `成功` / `失敗` / `スキップ` / `未確認` を選びます。
5. 必要ならメモ欄に状況を書きます。
6. `結果保存` で JSON と Markdown を保存します。

## 保存先

結果は既定で以下に保存されます。

`%LOCALAPPDATA%\YMMKeyboard\TestResults`

ファイル名は次の形式です。

- `ActionTest_yyyyMMdd_HHmmss.json`
- `ActionTest_yyyyMMdd_HHmmss.md`

## JSON / Markdown の見方

- JSON は機械処理向けです。
- Markdown は後から目視確認しやすい一覧です。
- どちらにも `ScenarioId` と `ActionId` が入ります。
- `UserMemo` も保存されます。

## 結果の意味

- `成功`: 期待どおり動いた
- `失敗`: 動かなかった、または想定外の挙動だった
- `スキップ`: その場では確認しない
- `未確認`: 条件不足などでまだ見ていない

## メモ欄

メモ欄には、実機で見えたことを短く残します。

例:

- 1フレーム進んだ
- TextItem では動いた
- YMM4 が前面でないと反応しなかった

## 対象 Action

このウィザードは、`ActionCatalog` に登録済みの通常操作を対象にします。

- Timeline
- Item
- ItemParameter
- Shortcut
- Template
- Other

## 対象外 Action

Diagnostics 系は対象外です。

- `diagnostics.command-list`
- `diagnostics.selected-item-type`
- `diagnostics.selected-item-properties`
- `diagnostics.timeline-position`
- `diagnostics.foreground-state`

`other.run-full-action-test` 自体も対象外です。

## 既知の制限

- `ItemParameter` は項目ごとの反映可否が YMM4 側の型や内部実装に依存します。
- `Scale` は `Zoom` として扱います。
- `Speed` は `PlaybackRate` として扱います。
- `StartFrame` は `Frame` として扱います。
- `EndFrame` は `Length` を調整して反映します。
- `X / Y / Zoom / Opacity / Rotation` は `Animation` 型のため、安全に更新できない場合は部分対応になります。
