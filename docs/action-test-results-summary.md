# Action Test Results Summary

## 実施日

- 2026-06-22

## 環境

- YMM4: `ゆっくりMovieMaker v4.53.0.5 Lite`
- 選択中アイテム型: `YukkuriMovieMaker.Project.Items.TextItem`

## 参照ログ

- `ActionTest_20260622_191956.json`
- `ActionTest_20260622_191956.md`

## 集計

- 成功: 8
- 失敗: 31
- スキップ: 13
- 未確認: 0
- 部分成功: 6 相当

## 見えた傾向

- `timeline.seek.plus-frame` / `timeline.seek.minus-frame` は安定して成功しました。
- `timeline.play` / `timeline.stop` / `timeline.go-start` / `timeline.go-end` / `timeline.zoom-in` / `timeline.zoom-out` は command binding の状態に依存しやすく、実行メッセージも不足していました。
- `item.parameter.adjust` のうち `Layer` / `StartFrame` / `EndFrame` / `Length` は成功しました。
- `item.parameter.adjust` の `X` / `Y` / `Scale` / `Opacity` / `Rotation` / `Speed` / `Volume` は `Animation` 型の安全更新が必要でした。
- `shortcut.send.tap.single` は単独キーの扱いが不十分でした。

## 今回の修正

- 総合検証ウィザード実行前に YMM4 main window を activate するようにしました。
- ショートカット単独キー送信を追加しました。
- ItemParameter で汎用 numeric member fallback を追加しました。
- Action 実行結果の詳細ログを保存するようにしました。
- Markdown に失敗項目一覧を追加しました。

## まだ Partial のまま残る理由

- `timeline.toggle-play` は command 候補は確認できていますが、CanExecute や状態依存があるため Partial のままです。
- `item.duplicate` は `コピー -> 貼り付け` fallback で対応しています。
- `Animation` 型の更新は内部構造に依存しすぎない範囲でしか触っていません。

## 既知の制限

- YMM4 の前面状態や選択状態により、同じ action でも結果が変わることがあります。
- Diagnostics 系は総合動作検証の対象外です。
