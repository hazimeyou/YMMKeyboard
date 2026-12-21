# 機能棚卸し・入力系の既知問題

対象 516440b。FW は firmware/src/RP2040TinyUsb/src、プラグインは ymm-plugin/src/YMMKeyboardPlugin 配下。以下はソース確認。全行とも今回の実機・YMM4本体受入は未実施。試験欄の「―」は直接対応する自動試験を基準ツリーで特定できなかったもの。M、H は末尾の合成試験。

|機能|実装箇所・現状|試験|問題と次の方針|
|---|---|---|---|
|物理キー・行列|main.c の main は逆走査を使用。6行出力×7列プルアップ、1ループ1行、5µs待機、末尾1msスリープ。SwitchLayout は通常30座標＋押込候補1|M|42点全部がキーではない。11点未割当。二重変換を優先修正|
|デバウンス・同時押し|poll_matrix_reverse_input で各点20ms安定後に変化を確定|―|短押しや同一走査内の複数送信の欠落候補。接点波形・ゴーストを測る|
|ロータリー回転|poll_rotary_input で GP0/1、16遷移表、同方向2カウント、反転時リセット、不正遷移は加算値クリア|Hは送信のみ|高速時ポーリング間の相飛びやCDCログ負荷を疑う。クリック数対edge/invalid/stepを比較|
|押し込み|KeyboardView.xaml は SW35、SwitchLayout は K_5_0。専用押下ピンの処理なし|M|行列経由の設計。実配線・実押下は要確認|
|USB HID|usb_descriptors.c と main.c。Vendor report 1、63バイト、K_row_col または SW36/37 に :P/:R|H|未準備・送信失敗時の再送なし。順序保証キューと切断時同期を検討|
|USB CDC・入力診断|main.c の HB、USB_EVENT、MATRIX_HID_FORMAL、ROTARY_STEP_RESULT、HID_DIAG 等|―|USBイベントキュー8件はHID再送用ではない。CDC非接続や行切れを欠測として扱い、連番追加を検討|
|識別・FW情報|USB 2E8A:4020、基板固有IDをserialに使用。FW_INFO は接続中に最大5回、rotary-detent-quality-rc2。HB約3秒周期|―|再接続でFW_INFO再取得保証なし。明示照会を検討|
|BOOTSEL・更新|FW README の物理BOOTSELと手動UF2、release.yml がUF2生成。ソフト移行・自動書込経路は基準で未確認|―|COM接続とストレージ起動は別。保守試験でデバイス消失と再列挙を確認、書込は別承認|
|認識・再接続|Hid/HidKeyboardLink.cs のフィルタ、usage FF00/1、候補群選択、約1秒再列挙、失敗path待機・除外|―|抜線後の除外継続や保留入力残留を測定。再列挙時は接続世代を更新|
|COM|SerialKeyboard/SerialKeyboardLink.cs のポートOpen、DTR、ReadLine。Keymacro が起動ポート管理|―|排他使用、番号変更、DTR、旧形式と診断行の不一致を切り分け。Open失敗と受信なしを別記録|
|複数台・UID|HID path別worker、Key/Keymacro.cs のリンク・UID別状態、Settings/YMMKeyboardSettings.cs のDevice辞書。HID補完UIDはVID/PID/メーカー/製品/serialのSHA256先頭16桁|―|製品文字列変更で別UID、serial欠落で衝突の恐れ。CDCの生UIDと自動統合しない。二台交差試験|
|単キー・組合せ|Keymacro のpressed/consumedと35ms単発保留、SwitchLayout.NormalizeCombination、UIとデバイス別に単体・組合せ設定|Mは前段のみ|重複P時の再予約、遅い同時押し、R欠落と抜線後の残留を試験。押下集合への追加結果も評価|
|ロータリー設定|Keymacro.HandleRotaryPressed の方向別感度閾値、設定パネル。解放は別処理|―|通常キーとは別経路。FWステップとアプリ感度の二重間引きを測定|
|仮想UI・割当|Views/KeyboardView、KeyboardMappingWindow、Mapping/MappingConverter.cs。直接名前を使用|―|実HID変換の誤りを仮想クリックで検出できない。方向表記も要照合|
|保存・復元・旧設定|YMMKeyboardSettings.json 読込・正規化、一時ファイル経由Replace/Move、バックアップは削除|SettingsCompatibilityTests|旧名・引数、v1→v2、廃止済shortcut.sendのUnsupportedを試験。移行前に別途退避し未知IDを保持|
|診断・操作実行|InputDiagnostics、PluginConnectionDiagnosticCollector、ActionTestWizard、ActionCatalog、ActionExecutorRegistry、個別Executor|ActionTestWizardTests、ActionCatalogTests、ActionResolutionTests、ExecutorTests|実画面への反映は別試験。診断は維持し個別実行を段階移行|
|対象・ビルド|YMMKeyboardPlugin.csproj は WPF x64 net10.0-windows、HidSharp 2.1.0、System.IO.Ports 10.0.2。Pico SDK/CMake/NinjaのFW|下記|対応範囲は参照DLLと実ホストの両方で規定する|
|CI・配布・更新|.github/workflows/release.yml は v* タグ、windows-latest、SDK 10.0.x、YMM4 DLL取得、ymme・UF2・NOTICE。Plugin/MyToolPlugin は IToolPlugin|―|workflowにdotnet testなし。専用Updater・Portal登録をこのツリーから確認できず。配布リストと更新通知の照合が必要|

## 文書差分と未統合成果

FW README の HB:<uid>、YMMK:<uid>:P:SW_00、ロータリー今後対応という説明は現在の主経路と異なる。実際は HB: fw=… uid=… と上記HID形式。前向き走査関数も残るが main から呼ばれない。履歴では 6477332 がUF2生成、516440b がキー送信ショートカット削除。ローカル651c2edのToolBox連携、eef4712系の入力ライフサイクル・組合せ試験、dbc989aのサービス試験、e3b601dの隔離調査、f5d6567系の.NET 11・UIスレッド・シーク修正は別成果。再利用前に各ツリーで以下の境界を再試験する。

## 検証記録

- SDK 11.0.101、Windows Desktop 10.0.16。既存の参照用 YukkuriMovieMaker*.dll を新規一時フォルダにコピーし、dotnet test YMMKeyboardPlugin.slnx -c Release -p:YMM4DirPath=<一時フォルダ> を実行。CopyToYMM4 のコピー先も一時領域。4.58.0.0（Lite、runtimeconfig net11.0）では CS1705 でビルド失敗、試験開始不可。別の一時フォルダに既存テスト出力由来の4.57.0.1参照を用意し --no-restore 付きで再実行、ビルド成功、49合格・失敗0・skip 0。FW全体はPico SDK設定・ARM GCCが見当たらず未ビルド。
- M は実 SwitchLayout.cs に System、System.Linq、System.Collections.Generic の using を補い PowerShell Add-Type で実行。全42点で TryGetMatrixSwitchName(row,col,out name) 成功時、HidKeyboardLink の int.Parse(name.Substring(2)) 相当を経て Keymacro と同じ TryGetSwitchName(id,out final) を呼んだ。31点中 SW01～06 と SW35 の7点一致、SW07/14/21/28 の4点は未知、残る20点は別名。例 K_1_1 → SW08 → 8 → SW07。名前と欠番を含む内部IDを二重変換している。実HIDやUI全体は通していない。旧割当がずれを補正している可能性があるため変換の変更と設定移行は分離する。
- 方向は両Linkの NormalizeRotarySwitchId と SwitchLayout.All が二回交換。FW CW → SW36 → 37 → SW36 → Keymacro表示 CW、KeyboardView表示「左回転」。CCW → SW37 → 36 → SW37 → CCW、表示「右回転」。表示差はソースで確認。実際の軸の正転方向は未確定。数値の片側だけを修正しない。
- H は main.c の emit_rotary_tap と send_hid_report をそのまま一時Cファイルへ抜き出し、MSVC x64 cl でコンパイル。ログ関数を無処理、tud_hid_report はpayload記録後true、tud_hid_ready は各タップのP/Rごとに指定値。emit_rotary_tap("SW36","CW",false,1,2) を準備状態00、10、01、11の順に呼び、送信なし、Pのみ、Rのみ、PとRを観測。8試行4失敗。行列も確定状態を送信前に更新。失敗条件下の片落ちを示し、現物の発生頻度は不明。
- 次の専用試験では各キー単発・組合せ間隔20/35/50ms、両方向各100クリック低速/高速・反転、押下中抜線/再接続、二台、COM占有/解放、サスペンド復帰を分ける。CDCの生座標・確定・送信結果からHID受信、UID、割当、実行回数まで突合。ログ不足は判定保留。意図しない実行・残留・欠落・重複・他台への混入ゼロを目標とする。
