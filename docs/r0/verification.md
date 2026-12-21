# 連携試験記録

Windows、SDK 11.0.101。公式 [v4.0.0](https://github.com/Dolphin-kun/ToolBoxPlugin/releases/tag/v4.0.0) の ToolBox_v4.0.0.ymme SHA256 E183E235F8C5084777EF4FC8E0522E7F3B7841DB6E8E40BC09790EA31EBE7072、ToolBox.dll 335E6FE1C02AA3E31A336D48CB31E56FB5E7B1422C0EBE6A9CD372E50DA23A5A。ホスト参照は Lite 4.58.0.0。独立STAプロセスで実DLLを参照し、タイムラインや設定を持たないテスト用Contextを注入した。パネル・YMM4プロセス・デバイスは使用せず。実機用の隔離済みプロフィールと専用プロジェクトを確認できず、既存導入版も3.0.0のため置換しなかった。

|対象|観測と判定|
|---|---|
|F01–02|PASS 単体。ファイル有無、ProductVersion 4.0.0+e8ee27a444dd9bd47eb281937bec3655cdb42654。ロードしたDLLに旧651c2edの探索型 ToolBox.Commons.ToolBoxCommandService なし。実ホストのロード検出は未試験|
|F03–04|PASS 実DLL。GetEntries 51、全定義58、Name重複なし。引数必須7件を除いた集合と一致。[明細](catalog.md)・[出力](probe/catalog.json)。別にShortcutDefinitions.Allowed 202件、14群、CommandType重複なし。ユーザー配置一覧・外部アドオンは未取得|
|F05・09–10|限定PASS。BookmarkToggleCommand は対象なしで不可。実 RunMacroItemCommand は null と空の設定を拒否。キー入力や割当を経由せず、Wait 150ms のみの MacroSettings を渡して定義の Execute を直接1回呼んだ。直後は実行不可、3秒以内に再度可能。実コマンドの再入制御を観測。編集結果や全段の成功、保存済みマクロ列挙は未確認|
|F06–08・12・15|BLOCKED 実ホストの再生停止、±1、プレビュー、パネル閉、非前面。実行対象の取得契約と安全なホストが必要|
|F11・14|限定PASS。自作 IToolBoxAddon の定義を直接取得し、±1の合成回転1万回で毎回 CanExecute と Execute、最終3332。カテゴリ出力追加前のDebug 4プロセスで0.6063 / 0.4276 / 0.4312 / 0.4287 ms（同期ループのみ）。外部アドオンDLLの動的ロード、USB、Dispatcher、描画、実シークの性能には換算不可。Loader は監視やファイル整理を伴うので呼ばず|
|F13・不一致|PASS 単体。Probe一式のみで Unavailable、旧DLL 3.0.0+d5505ece83a1bffd5def267badf247acc5f15c4d で Unsupported。いずれもInspect前に終了。製品起動、壊れたDLL、途中解除は未試験|

## 再現（PowerShell 7、docs/r0/probe から）

YMM4Root は上記 Lite 展開先、Archive は上記公式ファイルの絶対パスを指定する。別途 .NET 11 Desktop と SDK が必要。署名や版文字列のみで信頼せず、入力元を限定する。出力先を毎回新規にし、生成JSONは一時領域で比較する。

```powershell
$ErrorActionPreference = 'Stop'
if ((Get-FileHash $Archive).Hash -ne 'E183E235F8C5084777EF4FC8E0522E7F3B7841DB6E8E40BC09790EA31EBE7072') { throw 'archive' }
$tmp = New-Item -Type Directory (Join-Path $env:TEMP ([guid]::NewGuid()))
tar -xf $Archive -C $tmp.FullName ToolBox/ToolBox.dll
$r = Join-Path $tmp.FullName ToolBox
foreach ($f in 'YukkuriMovieMaker.dll','YukkuriMovieMaker.Plugin.dll','YukkuriMovieMaker.Controls.dll','YukkuriMovieMaker.Settings.dll','Microsoft.Xaml.Behaviors.dll','Newtonsoft.Json.dll','Vortice*.dll','SharpGen*.dll','NAudio*.dll','AvalonDock.dll') {
    Copy-Item (Join-Path $YMM4Root $f) $r
}
$b = Join-Path $tmp.FullName out
dotnet build -t:Rebuild -p:RefsDir=$r -o $b
if ($LASTEXITCODE) { throw 'build' }
Push-Location $tmp.FullName
try {
    & "$b\Probe.exe"
    if ($LASTEXITCODE -or !(Test-Path catalog.json)) { throw 'probe' }
    $negative = New-Item -Type Directory negative
    Copy-Item "$b\Probe.*" $negative
    & "$negative\Probe.exe" # Unavailable
    # 旧版試験時のみ、このnegativeに手元の公式v3 ToolBox.dllをコピーして再実行
} finally { Pop-Location }
```

最終版を新規一時領域で再実行し、ビルド警告・エラー0、JSONのSHA256一致、未導入・旧版の拒否を再確認した。基準のSwitchLayout.csもリンクし、[M試験](inventory.md)の一致7、別名20、未知4を再現する。これは現状の再現条件であり、修正後の期待値には使わない。

## ホスト受入の手順

使い捨てWindowsユーザーまたはVM内で、実設定・プロジェクト・アドオンの参照先が制作環境と共有されないことを確認。空のテスト設定から起動し、ロードパス、版、同一アセンブリかを記録。専用プロジェクトを2つ作り、片方のみ選択、対象なし、切替直後、閉じた直後を試す。前面／非前面、パネル未表示／開／閉、依存なし／旧／正規で同じ入力を流す。対象不定時と非前面は実行0を期待。再生状態、[フレーム番号](matrix.md)、変更対象とUndo一回・Redo後の値を照合。テストアドオンとマクロを追加・削除し割当保持と再解決、実行中の終了と重複拒否を確認。[入力試験](inventory.md)と同じ連番で受付・完了・表示の各時刻を計測し、結果不明を再試行しない。
