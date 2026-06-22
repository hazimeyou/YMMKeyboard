# Action Test Wizard

`other.run-full-action-test` から起動する総合動作検証ウィザードです。

## 起動方法

1. YMM4 のプラグイン設定で `other.run-full-action-test` を任意のキーに割り当てます。
2. そのキーを押すと、総合動作検証ウィザードが開きます。

## 画面構成

- 上部: タイトル、説明、進捗、保存状態
- 左側: シナリオ一覧
- 右側: 現在のテスト内容、詳細情報、準備手順、実行内容、期待結果、注意点
- 下部: メモ欄、結果ボタン、前へ / 次へ / 保存 / 中断

## 使い方

1. シナリオ一覧から対象を選びます。
2. 右側で準備手順と実行内容を確認します。
3. `テスト開始` を押して、通常の Action 実行経路で対象 Action を実行します。
4. 実行後に `成功` / `失敗` / `スキップ` / `未確認` を選びます。
5. 必要ならメモ欄に観察結果を書きます。
6. `結果を保存` で JSON と Markdown を保存します。

## ボタン説明

- `テスト開始`: 選択中シナリオを実行します
- `成功`: 期待どおり動いたときに記録します
- `失敗`: 動かなかった、または想定外だったときに記録します
- `スキップ`: 今回は確認しないときに記録します
- `未確認`: 条件不足などで未確認として記録します
- `前へ` / `次へ`: シナリオを移動します
- `結果を保存`: 現在の結果とメモを保存します
- `中断`: 保存するか確認して終了します

## 結果保存先

結果は既定で以下に保存されます。

`%LOCALAPPDATA%\YMMKeyboard\TestResults`

保存ファイル名:

- `ActionTest_yyyyMMdd_HHmmss.json`
- `ActionTest_yyyyMMdd_HHmmss.md`

保存成功時は、画面右上に保存先が表示されます。

## JSON / Markdown の見方

- JSON は機械処理向けです
- Markdown は人が読みやすい一覧です
- どちらにも `ScenarioId`、`ActionId`、`UserMemo` が入ります
- JSON には実行結果の詳細、Markdown には一覧表が入ります

## メモ欄の使い方

メモ欄は保存対象です。複数行で入力できます。

入力例:

- 反応なし
- TextItem では成功
- YMM4 非前面では失敗
- 1回目だけ遅い

保存前に内容を残したいときは、`結果を保存` を押してください。

## 保存のタイミング

- 結果ボタンを押した時点では、画面内の状態が更新されます
- ファイル保存は `結果を保存` を押したときに行います
- `前へ` / `次へ` / `中断` の前に、未保存の変更がある場合は確認します

## 未入力時の扱い

- 結果が未入力のまま `前へ` / `次へ` を押すと確認します
- 未保存の変更がある状態で移動する場合も確認します
- `中断` は保存確認を出します

## 対象 Action

このウィザードは `ActionCatalog` に登録済みの通常操作を対象にします。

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

- `ItemParameter` は YMM4 側の型や実装に依存します
- `Scale` は `Zoom` として扱います
- `Speed` は `PlaybackRate` として扱います
- `StartFrame` は `Frame` として扱います
- `EndFrame` は `Length` を調整して反映します
- `X / Y / Zoom / Opacity / Rotation` は `Animation` 型のため、安全に更新できない場合は部分対応になります
