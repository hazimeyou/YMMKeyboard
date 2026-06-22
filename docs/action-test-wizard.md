# Action Test Wizard

`other.run-full-action-test` から起動する総合動作検証画面です。
通常の Action 実行経路を使って、ActionCatalog に登録された動作を順番に確認できます。

## 起動方法

1. YMM4 のキー割り当てで `other.run-full-action-test` を割り当てます。
2. 割り当てたキーを押します。
3. 総合動作検証ウィザードが開きます。

## 使い方

1. 左側の一覧で確認したい Scenario を選びます。
2. 右側で準備手順、実行内容、期待結果、注意点を確認します。
3. 必要ならメモ欄に状況を書きます。
4. `テスト開始` を押して Action を実行します。
5. 実行後に `成功` / `失敗` / `スキップ` / `未確認` を記録します。
6. 必要に応じて `前へ` / `次へ` で進みます。
7. 最後に `結果を保存` を押します。

## 結果保存先

結果は既定で次に保存されます。

`%LOCALAPPDATA%\YMMKeyboard\TestResults`

保存ファイルは次の 2 つです。

- `ActionTest_yyyyMMdd_HHmmss.json`
- `ActionTest_yyyyMMdd_HHmmss.md`

## JSON / Markdown の見方

- JSON は機械処理しやすい完全な保存形式です。
- Markdown は人間が読みやすい確認用です。
- どちらにも `ScenarioId`、`ActionId`、`UserMemo`、実行結果が入ります。
- JSON には `ExecutionResult`、`ExecutionMessage`、`ExecutorName`、`ResolvedCommandName`、`ResolvedPropertyName`、`BeforeValue`、`AfterValue`、`ExceptionMessage`、`LogFilePath` も保存されます。
- Markdown には失敗項目の一覧を別セクションで出します。

## 結果の意味

- `成功`: 期待どおりに動いた。
- `失敗`: 期待どおりに動かなかった。
- `スキップ`: 条件が合わないので確認を飛ばした。
- `未確認`: まだ見ていない。

`Partial` 実装の Action が動いた場合は、状況に応じて `成功` または `部分成功` 相当としてメモを残してください。

## メモ欄

メモ欄は自由記入です。
次のような内容を残すと後から追いやすくなります。

- 反応なし
- 少し遅い
- TextItem では動いた
- YMM4 が前面でないと失敗した
- 別条件では失敗した

## 表示される情報

詳細欄には次の情報を表示します。

- ScenarioId
- ActionId
- Category
- ImplementationKind
- CommandStatus
- ParameterName
- Operation
- Value
- Parameters
- 実行状態
- 実行メッセージ

## 対象 Action

総合動作検証では、`ActionCatalog` の実装済み Action を実機確認しやすい順で並べています。

### 基本 Command 操作

- `timeline.play`
- `timeline.stop`
- `timeline.seek.plus-frame`
- `timeline.seek.minus-frame`
- `timeline.go-start`
- `timeline.go-end`
- `timeline.zoom-in`
- `timeline.zoom-out`
- `item.copy`
- `item.paste`
- `item.delete`

### ItemParameter 操作

`item.parameter.adjust` を ParameterName ごとに展開します。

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

### Shortcut 操作

- `shortcut.send`
- `other.key-a`
- `other.space`

### DirectApi 操作

- `template.load`
- `other.test-event`

### Partial 操作

- `timeline.toggle-play`
- `timeline.seek.plus-seconds`
- `timeline.seek.minus-seconds`
- `timeline.next-item`
- `timeline.prev-item`
- `timeline.selection-start`
- `timeline.selection-end`
- `timeline.layer-up`
- `timeline.layer-down`
- `item.duplicate`
- `item.split`
- `item.move-front`
- `item.move-back`
- `item.layer-up`
- `item.layer-down`
- `item.enable-toggle`
- `item.lock-toggle`
- `item.length-extend`
- `item.length-shrink`

## 対象外 Action

Diagnostics 系は総合動作検証から除外します。

- `diagnostics.command-list`
- `diagnostics.selected-item-type`
- `diagnostics.selected-item-properties`
- `diagnostics.timeline-position`
- `diagnostics.foreground-state`

`other.run-full-action-test` 自体も検証対象から除外します。

## 保存されるログ

Action 実行時には次の情報を残します。

- ScenarioId
- ActionId
- ActionCategory
- ImplementationKind
- CommandStatus
- Parameters
- StartedAt
- FinishedAt
- ElapsedMilliseconds
- ExecutionResult
- ExecutionMessage
- ExceptionType
- ExceptionMessage
- StackTrace

### Command 実行ログ

- 探索した command 候補
- 見つかった command 名
- `CanExecute` の成否
- `Execute` の結果
- fallback を使ったかどうか

### ItemParameter 実行ログ

- 対象 item 型
- 対象 property 名
- 解決された実 property 名
- property 型
- 更新前の値
- 更新後の値
- 更新できなかった理由

### Shortcut 実行ログ

- 送信キー
- 修飾キー
- KeyDown / KeyUp / Tap / Sequence
- 送信先ウィンドウ
- YMM4 前面判定
- SendInput 成否

## 失敗時に確認する場所

1. Markdown の `## 失敗項目`
2. JSON の `ExecutionMessage`
3. `%LOCALAPPDATA%\YMMKeyboard\_diagnostics`
4. YMM4 の前面状態
5. 選択アイテムの型と public property

## 既知の制限

- `Animation` 型は内部構造に依存しすぎない安全な範囲で更新します。
- YMM4 の前面状態や選択状態が必要な Action があります。
- 部分対応の Action は、環境や対象アイテムによって結果が変わります。

## 再開

保存済みの JSON を読み込めば、前回の結果を参照して続きから確認できます。
現時点では自動再開ではなく、保存結果を見ながら手動で再開する運用です。
