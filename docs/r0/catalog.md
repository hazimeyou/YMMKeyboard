# 公式DLLから取得した組込操作

ja-JP、追加アドオンなし。通常51件、19所有グループ。件数は GroupName ごと。設定の Category とは異なる。実行可能性は含まない。

## 設定型の Category 別集計

|Category|通常一覧|引数必須|計|
|---|---:|---:|---:|
|Animation|26|0|26|
|Audio|2|0|2|
|Layout|1|0|1|
|Shortcuts|0|1|1|
|Text|3|0|3|
|Timeline|19|1|20|
|Utility|0|5|5|

## アンカーポイント（9）

|Name|表示名|
|---|---|
|AnchorPointRightCommand|アンカーポイントを右へ|
|AnchorPointBottomRightCommand|アンカーポイントを右下へ|
|AnchorPointTopRightCommand|アンカーポイントを右上へ|
|AnchorPointBottomCommand|アンカーポイントを下へ|
|AnchorPointLeftCommand|アンカーポイントを左へ|
|AnchorPointBottomLeftCommand|アンカーポイントを左下へ|
|AnchorPointTopLeftCommand|アンカーポイントを左上へ|
|AnchorPointTopCommand|アンカーポイントを上へ|
|AnchorPointCenterCommand|アンカーポイントを中央へ|

## イージング（1）

|Name|表示名|
|---|---|
|ApplyEasingCommand|イージングを適用|

## グループ化（1）

|Name|表示名|
|---|---|
|InsertIntoGroupItemCommand|グループ化|

## シーンへ移動（1）

|Name|表示名|
|---|---|
|MoveToNewSceneCommand|新しいシーンへ移動|

## テキスト分割（1）

|Name|表示名|
|---|---|
|TextSplitterItemCommand|テキストを分割|

## ブックマーク（4）

|Name|表示名|
|---|---|
|BookmarkToggleCommand|ここをブックマーク|
|BookmarkClearCommand|すべて削除|
|BookmarkNextCommand|次のブックマークへ|
|BookmarkPreviousCommand|前のブックマークへ|

## ルビ振り（1）

|Name|表示名|
|---|---|
|RubyItemCommand|ルビを振る|

## レイヤー一括編集（2）

|Name|表示名|
|---|---|
|LayerEditorResetCommand|リセット|
|LayerEditorApplyCommand|適用|

## 位置を揃える（11）

|Name|表示名|
|---|---|
|ScreenAlignRightCommand|右に揃える|
|ScreenAlignBottomRightCommand|右下に揃える|
|ScreenAlignTopRightCommand|右上に揃える|
|ScreenAlignBottomCommand|下に揃える|
|ScreenAlignLeftCommand|左に揃える|
|ScreenDistributeHorizontalCommand|左右に等間隔に並べる|
|ScreenAlignBottomLeftCommand|左下に揃える|
|ScreenAlignTopLeftCommand|左上に揃える|
|ScreenAlignTopCommand|上に揃える|
|ScreenDistributeVerticalCommand|上下に等間隔に並べる|
|ScreenAlignCenterCommand|中央に揃える|

## 音声分離（1）

|Name|表示名|
|---|---|
|SeparateAudioItemCommand|音声を分離|

## 階段状に配置（2）

|Name|表示名|
|---|---|
|StaircaseItemCommand|階段状に配置|
|ReverseStaircaseItemCommand|逆向きに階段状に配置|

## 隙間チェック（3）

|Name|表示名|
|---|---|
|GapCheckSummaryCommand|隙間確認|
|GapCheckNextCommand|次の隙間へ|
|GapCheckPreviousCommand|前の隙間へ|

## 整列（2）

|Name|表示名|
|---|---|
|SortAscendingItemCommand|早い順に整列|
|SortDescendingItemCommand|遅い順に整列|

## 中間点ツール（3）

|Name|表示名|
|---|---|
|KeyFrameShiftLaterCommand|中間点を後ろにずらす|
|KeyFrameShiftEarlierCommand|中間点を前にずらす|
|KeyFrameReverseCommand|動きを反転|

## 長さを合わせる（4）

|Name|表示名|
|---|---|
|LengthFitToSeekCommand|シーク位置で終わるようにする|
|LengthFitShortestCommand|一番短いアイテムに揃える|
|LengthFitLongestCommand|一番長いアイテムに揃える|
|LengthFitToNextCommand|次のアイテムまで伸ばす|

## 動きのコピー（2）

|Name|表示名|
|---|---|
|MotionCopyCommand|動きをコピー|
|MotionPasteCommand|動きを貼り付け|

## 文字タグ（1）

|Name|表示名|
|---|---|
|TextTagCommand|文字タグ|

## 立ち絵配置（1）

|Name|表示名|
|---|---|
|TachiePlacerItemCommand|立ち絵を配置|

## 録音（1）

|Name|表示名|
|---|---|
|RecordingItemCommand|録音の開始/停止|

## 一覧外の引数必須定義（7）

|型|Name|表示名|
|---|---|---|
|Shortcut|ShortcutCommand|ショートカットを実行|
|SceneMover|MoveToSceneCommand|指定したシーンへ移動|
|Macro|RunMacroItemCommand|マクロを実行|
|Launcher|LaunchItemCommand|開く|
|ItemPreset|AddPresetItemCommand|保存したアイテムを追加|
|ItemPreset|SaveItemStockCommand|選んでいるアイテムを保存して紐づける|
|ItemPreset|OverwriteItemStockCommand|紐づけ先を選んでいるアイテムで上書きする|

## ショートカット引数の候補（202件、14グループ）

ShortcutDefinitions.Allowed の実測。前掲58定義とは別の集合。CommandType の重複なし。ホストでの利用可否・フォーカス条件は未検証。表の表示名はYMM4 4.58参照時の取得値。

### アイテム（26）

|CommandType|表示名|
|---|---|
|SplitCurrentPosition|再生位置で分割|
|SplitCurrentPositionItems|再生位置のアイテムを分割|
|ChangeItemLength|アイテムの長さを変更|
|ResetItemLength|アイテムの長さをリセット|
|Group|グループ化|
|Ungroup|グループを解除|
|ToggleGroup|グループ化/グループを解除|
|ToggleVisibility|アイテムを表示/非表示|
|EnableVisibility|アイテムを表示|
|DisableVisibility|アイテムを非表示|
|ToggleLock|プレビューエリアでの操作を有効化/無効化|
|Lock|プレビューエリアでの操作を無効化|
|Unlock|プレビューエリアでの操作を有効化|
|ToggleWaveform|波形を表示/非表示|
|EnableWaveform|波形を表示|
|DisableWaveform|波形を非表示|
|ToggleClipping|上のアイテムでクリッピングを有効化/無効化|
|EnableClipping|上のアイテムでクリッピングを有効化|
|DisableClipping|上のアイテムでクリッピングを無効化|
|SetToDefaultItem|デフォルトに設定|
|SetToCharacterVoice|ボイス設定をキャラクターに反映|
|SetToCharacterJimaku|字幕設定をキャラクターに反映|
|SetToCharacterFace|表情設定をキャラクターに反映|
|SeparateVoiceTextToTextItem|ボイスアイテムの字幕をテキストアイテムとして分離|
|CreateFaceItemFromVoiceItem|ボイスアイテムの表情を元に表情アイテムを作成|
|MonotonizeSelectedAquesTalkVoice|選択中のAquesTalk系ボイスを棒読み化|

### アイテムの追加（14）

|CommandType|表示名|
|---|---|
|AddVoiceItem|ボイスアイテム|
|AddTextItem|テキストアイテム|
|AddVideoItem|動画アイテム|
|AddAudioItem|音声アイテム|
|AddImageItem|画像アイテム|
|AddShapeItem|図形アイテム|
|AddTachieItem|立ち絵アイテム|
|AddFaceItem|表情アイテム|
|AddEffectItem|エフェクトアイテム|
|AddTransitionItem|場面切り替えアイテム|
|AddGroupItem|グループ制御|
|AddFrameBufferItem|画面の複製|
|AddSceneItem|シーンアイテム|
|AddFileItem|ファイルを追加|

### ウィンドウ・フォルダ（15）

|CommandType|表示名|
|---|---|
|OpenSettingWindow|設定|
|OpenScenarioWindow|台本編集|
|OpenDictionaryWindow|単語・発音辞書|
|OpenResourceWindow|使用素材一覧|
|OpenSearchWindow|検索|
|OpenReplaceWindow|置換|
|OpenVideoInfoEditorWindow|動画の設定|
|OpenCharacterEditorWindow|キャラクターの編集|
|OpenTemplateEditorWindow|テンプレートを編集|
|OpenVerticalLineSettingsWindow|グリッド設定|
|CreateNewWindow|新しいウィンドウを開く|
|OpenApplicationDirectory|アプリケーションフォルダを開く|
|OpenUserDirectory|ユーザーフォルダを開く|
|OpenPluginDirectory|プラグインフォルダを開く|
|OpenTemporaryDirectory|作業フォルダを開く|

### キャラクター・シーン（13）

|CommandType|表示名|
|---|---|
|ChangeCharacter|キャラクターを変更|
|ChangePreviousCharacter|前のキャラクターに変更|
|ChangeNextCharacter|次のキャラクターに変更|
|ChangeVoiceMode|音声追加モードを変更|
|CreateNewScene|新しいシーンを作成|
|DeleteScene|シーンを削除|
|RenameScene|シーンの名前を変更|
|SelectPreviousScene|前のシーンに切り替え|
|SelectNextScene|次のシーンに切り替え|
|MoveSceneLeft|シーンを左に移動|
|MoveSceneRight|シーンを右に移動|
|OpenScenePreviewWindow|シーンのプレビューを別ウィンドウで表示|
|SaveSceneAsTemplate|シーンをテンプレートとして保存|

### その他（11）

|CommandType|表示名|
|---|---|
|GenerateScenarioLineByAI|AIにセリフの続きを考えてもらう|
|FocusToDefaultPropertyEditor|編集エリアのセリフ欄/テキスト欄にフォーカスを移す|
|SaveLayoutPreset|プリセットを保存|
|ResetLayout|レイアウトをリセット|
|ResetUIScale|UIの拡大率を100%にリセット|
|ExportLogFile|ログファイルを出力|
|OpenAboutWindow|ゆっくりMovieMakerについて|
|OpenFeedbackWindow|フィードバックを送信|
|OpenUpdaterWindow|YMM4のバージョンを変更する|
|CloseWindow|ウィンドウを閉じる|
|Exit|終了|

### テンプレート（17）

|CommandType|表示名|
|---|---|
|SaveTemplate|テンプレートに登録|
|ImportTemplate|テンプレートをインポート|
|ExportItemTemplate|選択中のテンプレートをエクスポート|
|ExportVideoEffectTemplate|テンプレートをエクスポート|
|ExportAudioEffectTemplate|テンプレートをエクスポート|
|OpenTemplateMenu|テンプレート一覧を開く|
|OpenVoiceTemplateMenu|ボイステンプレート一覧を開く|
|OpenTextTemplateMenu|テキストテンプレート一覧を開く|
|OpenVideoTemplateMenu|動画テンプレート一覧を開く|
|OpenAudioTemplateMenu|音声テンプレート一覧を開く|
|OpenImageTemplateMenu|画像テンプレート一覧を開く|
|OpenShapeTemplateMenu|図形テンプレート一覧を開く|
|OpenEffectTemplateMenu|エフェクトテンプレート一覧を開く|
|OpenFrameBufferTemplateMenu|画面の複製テンプレート一覧を開く|
|OpenGroupTemplateMenu|グループ制御テンプレート一覧を開く|
|OpenTachieTemplateMenu|立ち絵テンプレート一覧を開く|
|OpenFaceTemplateMenu|表情テンプレート一覧を開く|

### プロジェクト（12）

|CommandType|表示名|
|---|---|
|CreateProject|プロジェクトを新規作成|
|OpenProject|プロジェクトを開く|
|CloseProject|プロジェクトを閉じる|
|SaveProject|プロジェクトを保存|
|SaveProjectAs|プロジェクトを別名で保存|
|OpenScenarioFile|台本ファイルを開く|
|ImportSubtitleFile|字幕ファイルをテキストアイテムとしてインポート|
|ImportSubtitleFileAsVoiceItem|字幕ファイルをボイスアイテムとしてインポート|
|OutputVideo|動画出力|
|OutputExo|Exo出力|
|SaveThumbnail|サムネイル画像を出力|
|SaveThumbnailToClipboard|サムネイル画像をクリップボードに出力|

### レイヤー（8）

|CommandType|表示名|
|---|---|
|AddLayer|追加(_L)|
|DeleteLayer|削除(_D)|
|MoveUpLayer|上へ移動(_W)|
|MoveDownLayer|下へ移動(_S)|
|ToggleLayerVisibility|表示(_V)|
|DisableOtherLayers|他のレイヤーを非表示|
|EnableAllLayers|すべてのレイヤーを表示|
|ResetAllLayerSettings|すべてのレイヤー設定を初期化|

### 再生（15）

|CommandType|表示名|
|---|---|
|PlayPause|再生/一時停止|
|Stop|停止|
|SeekToStart|動画の先頭に移動|
|SeekToEnd|動画の末尾に移動|
|SeekToPreviousFrame|前のフレームへ移動|
|SeekToNextFrame|次のフレームへ移動|
|SeekToPreviousSecond|1秒前へ移動|
|SeekToNextSecond|1秒先へ移動|
|SeekToPrevEditPoint|前の編集点へ移動|
|SeekToNextEditPoint|次の編集点へ移動|
|ToggleRepeat|リピート再生を切り替え|
|PlaybackRateDown|再生速度を下げる|
|PlaybackRateUp|再生速度を上げる|
|PlaybackRateReset|再生速度をリセット|
|ReloadPlayer|プレイヤーを再読み込み|

### 整列・移動（19）

|CommandType|表示名|
|---|---|
|AlignItemsLeft|アイテムを左寄せ|
|AlignItemsRight|アイテムを右寄せ|
|AlignItemsCenter|アイテムを中央寄せ|
|AlignItemsHorizontal|アイテムを横一列に整列|
|AlignItemsVertical|アイテムを縦一列に整列|
|AlignPositionAndLengthToAboveItem|上のアイテムに揃える|
|AlignPositionAndLengthToBelowItem|下のアイテムに揃える|
|AlignHeadToAboveItem|先頭を上のアイテムに揃える|
|AlignTailToAboveItem|末尾を上のアイテムに揃える|
|AlignHeadToBelowItem|先頭を下のアイテムに揃える|
|AlignTailToBelowItem|末尾を下のアイテムに揃える|
|MoveSelectedItemsToLeftFrame|前のフレームに移動|
|MoveSelectedItemsToRightFrame|次のフレームに移動|
|MoveSelectedItemsToUpLayer|上レイヤーに移動|
|MoveSelectedItemsToDownLayer|下レイヤーに移動|
|MoveSelectedItemsToPreviousSecond|1秒前に移動|
|MoveSelectedItemsToNextSecond|1秒後に移動|
|MoveToHigherLayer|上のレイヤーへ移動|
|MoveToLowerLayer|下のレイヤーへ移動|

### 選択（10）

|CommandType|表示名|
|---|---|
|SelectAll|すべて選択|
|SelectRightItems|右のアイテムをすべて選択|
|SelectLeftItems|左のアイテムをすべて選択|
|SelectRightItemsOfSelectedItems|選択中のアイテムの右のアイテムを選択|
|SelectLeftItemsOfSelectedItems|選択中のアイテムの左のアイテムを選択|
|SelectUpItem|ひとつ上のアイテムを選択|
|SelectDownItem|ひとつ下のアイテムを選択|
|SelectLeftItem|ひとつ左のアイテムを選択|
|SelectRightItem|ひとつ右のアイテムを選択|
|SelectCurrentPositionItems|再生位置のアイテムを選択|

### 中間点（9）

|CommandType|表示名|
|---|---|
|AddKeyFrameAtCurrentFrame|現在の再生位置に中間点を追加|
|RemoveKeyFrameAtCurrentFrame|現在の再生位置の中間点を削除|
|AddKeyFrameAtCursorPosition|カーソル位置に中間点を追加|
|RemoveKeyFrameAtCursorPosition|カーソル位置の中間点を削除|
|AddSymmetricKeyFrames|対称位置に中間点を追加|
|DistributeKeyFramesEvenly|中間点を均等配置|
|SplitAtKeyFrame|中間点で分割|
|SplitAtAllKeyFrames|全ての中間点で分割|
|RemoveAllKeyFrames|全ての中間点を削除|

### 表示（15）

|CommandType|表示名|
|---|---|
|ZoomInTimeline|タイムラインを拡大|
|ZoomOutTimeline|タイムラインを縮小|
|ZoomInPreview|プレビューを拡大|
|ZoomOutPreview|プレビューを縮小|
|FitPreviewZoom|プレビューをフィット表示|
|SizeUpLayer|レイヤーの高さを上げる|
|SizeDownLayer|レイヤーの高さを下げる|
|SizeUpToolBar|ツールバーの高さを上げる|
|SizeDownToolBar|ツールバーの高さを下げる|
|ToggleVerticalLine|グリッド線を表示/非表示|
|EnableVerticalLine|グリッド線を表示|
|DisableVerticalLine|グリッド線を非表示|
|SwitchControlPointVisibility|制御点の表示を切り替え|
|TogglePeakMeterVisibility|ピークメーターを表示|
|ToggleLoudnessMeterVisibility|ラウドネスメーターを表示|

### 編集（18）

|CommandType|表示名|
|---|---|
|Undo|元に戻す|
|Redo|やり直し|
|Cut|切り取り|
|Copy|コピー|
|Paste|貼り付け|
|Clone|複製|
|Delete|削除|
|DeleteAndMoveAll|削除して左寄せ|
|DeleteAndMoveLayer|削除してレイヤーを左寄せ|
|CopyCurrentPositionItems|再生位置のアイテムをコピー|
|CutCurrentPositionItems|再生位置のアイテムを切り取り|
|DeleteCurrentPositionItems|再生位置のアイテムを削除|
|DeleteItemSpace|隙間を削除|
|DeleteAllLayerSpaces|レイヤーの隙間をすべて削除|
|DeleteTimelineSpace|隙間を削除|
|DeleteAllTimelineSpaces|タイムラインの隙間をすべて削除|
|DeleteIsolatedRanges|他にアイテムが存在しない区間を削除|
|AddTimelineSpace|空白を追加|

ToolBox 由来の一覧データに関する表示は [MIT許諾文](ToolBox-LICENSE.txt) を参照。YMM4 のコマンド名は照合用。
