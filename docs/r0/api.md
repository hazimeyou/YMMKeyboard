# ToolBox 連携面と操作一覧の設計判断

## 調査範囲

2026-12-22、[最新安定リリース v4.0.0](https://github.com/Dolphin-kun/ToolBoxPlugin/releases/tag/v4.0.0) の[タグ 3a18c17](https://github.com/Dolphin-kun/ToolBoxPlugin/tree/3a18c174f1e82f1b6dc9f0201daae1e00eacd416) は ToolBox.csproj が **3.0.0**。一方 [main 2642ba1](https://github.com/Dolphin-kun/ToolBoxPlugin/tree/2642ba1e47e51fa10a355668fd3308e98c7bef65/ToolBoxPlugin) は **4.0.0** で v4.0.0 ブランチ e8ee27a444dd9bd47eb281937bec3655cdb42654 と同一ツリー。タグから145ファイル差があり、タグではマクロのショートカットに CommandSettings と RoutedCommand を使う。以下は main の ToolBoxPlugin/ 以下を基準にした**ソース確認**。配布バイナリの検証範囲は PoC の結果に従う。ホスト内の実行保証は含まない。

## B01–B13　提供と呼び出しの境界

- **B01–03** WPF ツールの ViewModel/ToolBoxViewModel.cs がパネル、コマンド、タイムライン情報を結合する。README「アドオンの作り方」と SampleAddon が示す拡張点は ToolBox 本体を参照してアイテムを追加する方式。独立した外部実行 SDK や互換性保証付きの CommandService は両ツリーで確認できない。以下の Catalog、Loader、ViewModel、MacroCommand、ShortcutDefinitions、YmmCommand は C# public でも、別プラグイン向けの正式契約として扱わない。
- **B04–05** Commons/IToolBoxAddon.cs は Name・Description・Author・Version・RepositoryUrl と GetDraggableItems / GetSettings を提供。入力常駐やホスト初期化完了を通知する契約はない。Commons/IToolBoxContext.cs は nullable な SelectedItems、Timeline、Scenes、UndoRedoManager と FindItemSettings&lt;T&gt; を操作側に渡す。全コマンドを呼ぶサービスは含まない。
- **B06–07** Commons/DraggableItem.GetCommandDefinitions が Items/ToolItemCommandDefinition.cs の定義を返す。VM の RegisterItem は SettingsType 単位で登録し、private RegisterCommands は CanExecute と Execute に VM 自身および引数を渡す ActionCommand を Commands[Name] に代入。ビューの同名依存関係プロパティに結合する。
- **B08–09** Commons/CommandCatalog.GetEntries は ItemCatalog.GetDraggableItems（組込＋ロード済み拡張）から RequiresItemParameter を除き、Name の ordinal 重複は先勝ち。対して VM 辞書は後勝ちになり得る。必ず生定義でも重複を検出して曖昧な割当を停止する。表示名による照合は禁止。ID の将来不変性は未確認。
- **B10–11** 実装上は VM.Commands で再解決し CanExecute(param) 後に Execute(param)。定義は object? または引数なし。RequiresItemParameter は型・範囲・既定値を示さない。Items/Shortcuts/Shortcut.cs の ShortcutCommand は CanExecute が常に真でも ShortcutSettings 以外では何もしない。Items/Shortcuts/ShortcutDefinitions.cs の Allowed / Find(CommandType) は別一覧で、CommandRegistry のキーを列挙値に変換する。各定義の CanExecute(ctx) を追加確認。レイヤー等はコンテキストから導出され、任意の数値差分を一律には渡せない。
- **B12** マクロは配置した MacroSettings の Steps を設定画面で編集する。VM.GetAllPlacedItems() を MacroSettings に絞り Id（Guid）と Label を得る余地がある。FindPlacedItem で再取得して RunMacroItemCommand に設定実体を渡す。Items/Macro/MacroCommand.cs は待機、ショートカット、配置 ID、コマンド名を順次処理。名前未解決はダイアログと中断、配置欠落や実行不可ではスキップもある。Run は非同期処理の完了を返さず static isRunning で重複を抑止。外部からの登録・永続一覧・完了通知は未確認。
- **B13** Commons/AddonLoader.GetLoadedAddons の DraggableItems と定義を対応付けて由来を推定できる。実行は B10 と同様。アドオン名や RepositoryUrl は一意性保証なし。AddonsChanged で再列挙し、collectible AssemblyLoadContext の型やデリゲートを保持しない。VM の HandleAddonsChanged は新規登録と孤立配置削除を行うため、古い Commands だけで存在判定せず、検出目的で再ロードを強制しない。

## B14–B25　メタデータと実行時の限界

|対象|取得できる情報と不足|
|---|---|
|B14–16 通常操作|CommandCatalogEntry の CommandName、DisplayName、GroupName、IconPath。GroupName は設定型から得る所有者表示名等。Settings/ToolItemSettings の Category・Description はアイテム単位。個別操作の説明ではない。|
|ショートカット|ShortcutDefinition に CommandType、DisplayName、DefaultLabel、Description、Group、IconPath。Allowed は static readonly。通常操作一覧への単純加算は重複のおそれがある。|
|引数・既定値|ItemCatalog.GetSettingsPrototypes で設定候補を調べられるが操作別スキーマはない。型を理解した操作のみ許可し、未知の引数は編集不可にする。|
|B17–18 実行可否|VM の選択更新は RaiseAllCanExecuteChanged を呼ぶ。全条件の通知保証はない。Commons/UiThread、WPF Resources、MainWindow に依存するので HID スレッドから直接触れず UI Dispatcher 上で直前に再確認。|
|B19–20 履歴と表示|Items/Sort/SortCommand.cs では RefreshTimelineLengthAndMaxLayer と UndoRedoManager.Record が個別に呼ばれる。UndoLayoutCommand / RedoLayoutCommand はパネル配置履歴用。全操作共通の Undo 単位、描画完了通知は未確認。二重記録を避ける。|
|B21 シーク|SeekToPreviousFrame / SeekToNextFrame は Commons/YmmCommand 経由で MainWindow を対象に CommandRegistry へ渡す。Items/Bookmarks と GapCheck の CurrentFrame 直接代入は別経路。どちらも描画成功を証明しない。専用連番映像でフレーム値・表示番号・選択アイテム位置を前後比較する。|
|B22–23 選択・値|SetTimelineToolInfo と Timeline_PropertyChanged が選択を同期。実行直前に対象シーン・選択を再検査し、選択変更をまたいだ値編集は中止。型付き YmmCommand.Execute&lt;TParameter&gt; の存在だけでは全プロパティ編集を保証できない。|
|B24 連続入力|同期デリゲートに流量制御は見当たらない。処理中マクロへの再入力は拒否し、シークは順序付き有界キューで処理。境界で結果が変わるため逆方向を相殺しない。|
|B25 初期化|VM 構築時に設定初期化、LoadAddons、パネル生成、登録、イベント購読、instances 追加。タイムラインは別途供給される。他プラグインとの順序保証は未確認。DLL 検出だけで準備完了にしない。|

## B26–B30　配布と利用条件

- **B26–28** タグ・main は net10.0-windows10.0.19041.0。main の ToolBox.csproj は YukkuriMovieMaker 本体・Controls・Plugin、Newtonsoft.Json、NAudio 系、SharpGen.Runtime 系、Vortice 系を参照し Generator をビルド時に利用。SampleAddon は同じ対象で本体プロジェクト参照。README の配置先は YMM4 配下 user/plugin/ToolBox/Addons。LICENSE は MIT、Copyright (c) 2026 いるかぁぁ。複製・重要部分の再配布では著作権表示と許諾文を保持する。依存 DLL や第三者アドオンの条件は別確認。公式配布から別途導入し同梱しない方針を推奨。
- **B29** VM.Instance は timeline ありの最後の VM、次いで最後の VM を選び、Dispose で一覧から外れる。非表示と破棄は区別が必要。全破棄後は配置一覧が空になり得る。静的ショートカットの一部は VM 不要でも、パネル未生成・閉鎖後の全面動作や複数パネルの対象一致は保証できない。
- **B30** README のキー受信範囲は YMM4 に届いた入力。YmmCommand は MainWindow を渡し例外時 false を返すが前面判定は見当たらず、ShortcutDefinition.Execute は void。HID 側で非アクティブ時は既定拒否し、復帰時に保留入力を再生しない。

## E　更新時の扱い

起動・設定画面表示・明示更新時に一覧を再構築し、アドオン変更後は UI キューで再取得。配置とマクロは編集後にも再読込し、実行時は最新の ID を再解決する。全種別共通の変更通知は未確認。更新版は再起動後に能力を再確認する。種別、提供元、ID、引数バージョン、最終表示名を保存し、改名時は表示だけ更新。削除・一時欠落・未初期化は区別して警告付きで割当を残す。ID 変更は確認済み変換表とバックアップ、利用者確認を条件とし、自動類推しない。

代替案として動的列挙できない版では、版固定の検証済み一覧は検索に使えるが追加操作を拾えず陳腐化する。手動 ID 登録は拡張可能でも誤入力を検出しにくい。どちらも実行前の解決ができない項目は無効にし、過去の一覧を実行許可の根拠にしない。

## 外部 API 追加の依頼案（未投稿）

> YMMKeyboard から、ToolBox の組込操作・ショートカット・配置マクロ・アドオンを、パネルの表示状態に依存せず呼べる公開窓口をご検討いただけますか。API 版・準備状態・対応能力、安定した提供元と操作 ID、表示名・分類・説明、型・範囲・単位・既定値、変更通知、旧 ID の対応があると設定を保全できます。対象タイムラインを明示した実行可否と理由、UI スレッドへの転送、実行受付と完了・拒否・失敗の区別、マクロ再入時の扱い、シーク描画と Undo の保証範囲もご教示ください。対応 YMM4 版と外部参照用の配布条件、互換性方針を併せて公開いただけると助かります。
