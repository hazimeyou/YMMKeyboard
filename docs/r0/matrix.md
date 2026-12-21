# 操作移行表

対象は 516440b の ymm-plugin/src/YMMKeyboardPlugin/Actions/ActionCatalog.cs の固定定義。Timeline 17、Item 13、その他10。AddRemovedAction の shortcut.send、other.key-a、other.space は旧設定解決用で除外。651c2ed、eef4712、e3b601d、f5d6567 の未統合系統は別に toolbox.command（CommandName）を追加し、ToolBoxカテゴリには実行時の動的定義を返す。この追加入口はバージョン別のサービス有無に依存する UNKNOWN。固定40の分母に混ぜない。

**DIRECT 0、MACRO 18、ADDON 3、PARAMETER 7、KEEP 7、UNSUPPORTED 1、UNKNOWN 4。** 分類はソース比較。MACRO 18件の全段のCommandTypeは[実取得した202候補](catalog.md)にも存在。移行完了・実行同等性確認は0件。

- 旧動作は同ディレクトリの TimelineCommandCatalog、ItemCommandCatalog、各 ActionExecutor を優先。docs/action-list.md の再生単独表記と異なり実装候補は再生/一時停止。
- ToolBox main 2642ba1 の ToolBoxPlugin/Items/Shortcuts/ShortcutDefinitions.cs の Commands メンバーを候補欄に記載。これは外部用コマンドIDではない。実値は id.Key から解決する CommandType。MACRO は既存のコマンド経路を手動で構成できる候補。ToolBox ID は共通で RunMacroItemCommand、必要引数は MacroSettings、各段は Shortcut と対応する ShortcutCommand 値。指定がなければ旧側の追加引数なし。複製は2段。単独の ShortcutCommand は ShortcutSettings を要求。Items/Macro/MacroCommand.cs の RunShortcut は定義を検索して Execute を呼び、段ごとの成功や実行完了を返さない。未解決・再入中の無実行に注意。いずれも RequiresItemParameter により Commons/CommandCatalog.cs の通常一覧外。外部からの直接起動を前提にしない。
- ADDON は Commons/IToolBoxContext.cs の SelectedItems、Timeline、UndoRedoManager を使える場合の新規開発案。登録済みIDなし。値ごとの固定コマンド化または引数契約追加が必要。PARAMETER は近似操作があっても値の伝達が未解決。UNKNOWN と UNSUPPORTED の候補は自動置換禁止。全件で旧設定を保持する。

|旧ID|分類|ToolBox候補・近似機能|必要値・差異・要確認点|
|---|---|---|---|
| `timeline.play` | MACRO | PlayPause | 旧実装も再生/一時停止を参照。再生中の再押下は開始保証なし |
| `timeline.stop` | MACRO | Stop | 一時停止との違いと停止後位置を確認 |
| `timeline.toggle-play` | MACRO | PlayPause | 再生中と停止中で逆遷移を確認 |
| `timeline.seek.plus-frame` | PARAMETER | SeekToNextFrame | Frames=1以上。複数送りの回数と末尾制限 |
| `timeline.seek.minus-frame` | PARAMETER | SeekToPreviousFrame | Frames=1以上。複数戻しと先頭制限 |
| `timeline.seek.plus-seconds` | PARAMETER | SeekToNextSecond | Seconds≧0.1。端数秒と次の秒境界の違い |
| `timeline.seek.minus-seconds` | PARAMETER | SeekToPreviousSecond | Seconds≧0.1。端数秒と前の秒境界の違い |
| `timeline.go-start` | MACRO | SeekToStart | 選択範囲開始との区別 |
| `timeline.go-end` | MACRO | SeekToEnd | 最終表示フレームと終端の差 |
| `timeline.next-item` | MACRO | SeekToNextEditPoint | 旧候補も次の編集点。次アイテム先頭とは限らない |
| `timeline.prev-item` | MACRO | SeekToPrevEditPoint | 前の編集点。複数レイヤーで対象を確認 |
| `timeline.selection-start` | ADDON | — | 選択先頭を算出してシーク。旧候補SelectLeftItem相当では選択変更 |
| `timeline.selection-end` | ADDON | — | 選択末尾の包含規則が必要。SelectRightItemでは選択変更 |
| `timeline.zoom-in` | MACRO | ZoomInTimeline | プレビュー倍率との混同を避け上限確認 |
| `timeline.zoom-out` | MACRO | ZoomOutTimeline | 下限と中心位置を確認 |
| `timeline.layer-up` | UNKNOWN | SelectUpItem | 上のアイテム選択とアクティブ層変更は別。MoveUpLayerは層移動の危険 |
| `timeline.layer-down` | UNKNOWN | SelectDownItem | 空層での動作不明。MoveDownLayerは層移動の危険 |
| `item.delete` | MACRO | Delete | フォーカス依存。詰め削除を避ける |
| `item.copy` | MACRO | Copy | 文字列選択中の誤コピーを防ぐ |
| `item.paste` | MACRO | Paste | クリップボード形式、挿入層と時刻 |
| `item.duplicate` | MACRO | Copy→Paste | 旧フォールバック相当。途中失敗とクリップボード上書き。Cloneも別途比較 |
| `item.split` | MACRO | SplitCurrentPosition | 選択のみかカーソル全体かSplitCurrentPositionItemsと比較 |
| `item.move-front` | UNKNOWN | MoveToHigherLayer | 旧候補は上へ移動。時間軸と重なり順の意図未確定 |
| `item.move-back` | UNKNOWN | MoveToLowerLayer | 旧候補は下へ移動。時間方向なら別コマンド |
| `item.layer-up` | MACRO | MoveSelectedItemsToUpLayer | 選択物の移動。最上層、衝突時を確認 |
| `item.layer-down` | MACRO | MoveSelectedItemsToDownLayer | 最下層と複数選択を確認 |
| `item.enable-toggle` | MACRO | ToggleVisibility | 旧表示候補に対応。音声の無効化まで同一とは限らない |
| `item.lock-toggle` | MACRO | ToggleLock | 取得名はプレビューエリアでの操作可否。全編集ロックと混同せず、混在選択の反転規則を確認 |
| `item.length-extend` | PARAMETER | ChangeItemLength | 旧増分指定なし。正の差分を直接渡せる保証なし |
| `item.length-shrink` | PARAMETER | ChangeItemLength | 旧短縮も同一候補。負の差分と最小長の指定が必要 |
| `item.parameter.adjust` | ADDON | — | 下表の対象・値を受ける追加実装が必要 |
| `template.load` | UNSUPPORTED | ImportTemplate | TemplateName、ApplyToTimeline=true、Layer=1。指定YMMTの読込と配置の一括代替は未確認 |
| `shortcut.command` | PARAMETER | ShortcutCommand | CommandNameとRequireForeground。CommandTypeへの変換と前面化方針が必要。未収録名は不可 |
| `diagnostics.command-list` | KEEP | — | YMMコマンド一覧ログとToolBox一覧は別 |
| `diagnostics.selected-item-type` | KEEP | — | 選択型の診断 |
| `diagnostics.selected-item-properties` | KEEP | — | 選択公開プロパティ診断 |
| `diagnostics.timeline-position` | KEEP | — | シークの位置観測。画面更新証明には不足 |
| `diagnostics.foreground-state` | KEEP | — | 前面判定の診断 |
| `other.test-event` | KEEP | — | キー入力試験 |
| `other.run-full-action-test` | KEEP | — | 既存総合ウィザードを保持 |

## item.parameter.adjust の内訳

Target は SelectedItems または ActiveItem、Operation は Add / Subtract / Set、Value は小数（既定1）。既定は SelectedItems、X、Add。以下はいずれも ADDON 案で対応ID未確認。選択なしや非対応型では変更せず、複数対象の部分失敗とUndoを検証する。

|ParameterName|移植時に照合する内容|
|---|---|
|X|水平位置の単位、キーフレーム|
|Y|垂直位置の符号、キーフレーム|
|Scale|拡大率の百分率と倍率|
|Opacity|不透明度の範囲と丸め|
|Rotation|角度単位と周回|
|Volume|音声対応型と音量単位|
|Speed|素材の再生速度と長さの連動。プレイヤー速度変更は対象外|
|Layer|整数化、層境界、重なり|
|StartFrame|開始時刻と終端保持の有無|
|EndFrame|終端包含と長さ再計算|
|Length|最小フレーム数、後続衝突|

## シークの受入条件

TimelineActionExecutor.SeekFrames はコマンド成功時に単発で返り、計算した差分を直接使うのはフォールバック時。SeekSeconds はFPSが取れなければ60、四捨五入（中間値はゼロから遠い側）、最低1フレーム。単純反復では端数・遅延・入力脱落を評価できない。

専用プロジェクトでフレーム番号を焼き込んだ素材を使い、先頭・中央・末尾、選択あり/なし、異なるFPSで単発±1、±複数、0.1秒、方向反転連打を実施。入力列、受付数、最終位置、プレビュー内番号と更新時刻、選択物の位置不変を同時記録し、追加クリックなしで一致することを確認する。パネル閉・非前面も別測定。R0の表はこの実機試験を未実施。
