# 標準プラグインポータルと更新

対象は YMM4 Lite 4.58.0.0、Windows x64、.NET 11。プラグインの更新確認と基板のファームウェア更新は独立している。ポータルで UF2 を選択する手順はない。

## 導入と確認

1. 試験用 YMM4 を終了し、旧プラグイン一式を別の場所へコピーする。DLL と同じフォルダーの `settings/YMMKeyboardSettings.json` を必ず含める。普段の制作環境と関連付けた拡張子を直接開かず、試験用のインストーラーと導入先を確認する。
2. [v0.1.0 のツール](https://github.com/hazimeyou/YMMKeyboard/blob/v0.1.0/ymm-plugin/src/YMMKeyboardPlugin/Plugin/MyToolPlugin.cs) には更新情報を返す実装がない。最初の移行は対象版の `YMMKeyboardPlugin.ymme` を手動導入する。4.57 用の .NET 10 版には今回のポータル連携を組み込まない。
3. YMM4 を再起動し、「ファイル」→「設定」→「プラグイン」→「プラグイン一覧」でロードを確認する。「ツール」→「ユーティリティ」→「プラグインポータル」で YMMKeyboard を検索する。インストール済みの版と公開版を照合し、導入済みと同じ版・旧版には更新表示が出ないことを確認する。
4. 新しい正式版の公開・一覧反映後、更新表示と GitHub の配布元を照合する。更新時はポータルでダウンロードし、対象の .ymme だけを選んでインストールする。手動ダウンロードは更新判定とは別の操作なので、候補版より古い公開版を選ばない。再起動して版、デバイス UID、単独・組み合わせ・回転の割り当て、UI キーボードとの区別を確認する。旧設定の行列キーの確認手順は [R1 受入メモ](r1-acceptance.md) を参照。
5. 不整合があれば入力を止め、YMM4 を終了して新しい状態を別途保存し、退避した旧プラグインと設定を一緒に戻す。配布物に設定ファイルは含めないが、インストーラーが既存フォルダーをどう扱うかは実環境での確認が必要。

## 4.58.0.0 の照合規則

- [公式リリース](https://manjubox.net/ymm4/release/4.58.0.0/) に更新確認と .NET 11 移行の記載がある。`MyToolPlugin.Updater` は `IPlugin.Updater` に対して標準の `GitHubReleasesPluginUpdater<MyToolPlugin>("hazimeyou", "YMMKeyboard")` を返す。API はこの版で Beta 扱い。独自通信、起動時の独自確認、ダウンロード処理は追加しない。
- [公式リソース](https://manjubox.net/resources/) の [GitHub 公開一覧](https://manjubox.net/api/ymm4plugins/github/list) で 2026-12-25 に `hazimeyou/YMMKeyboard`、`v0.1.0`、`prerelease=false`、`YMMKeyboardPlugin.ymme` を確認した。取得データの `crawled_at` は `2026-12-24 20:30:43`。別の [カタログ](https://manjubox.net/ymm4plugins.yml) は未取得。新規登録申請はしていない。
- 付属 Community DLL の情報バージョンに対応する [PluginUpdateChecker.cs](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/3cfac0bab169bfdc51326c44c732ec140e91896b/YukkuriMovieMaker.Plugin.Community/Tool/PluginPortal/Model/PluginUpdateChecker.cs) によると、インストール済みの通知はユーザープラグインの Updater を参照する。GitHub の所有者とリポジトリ名は大文字・小文字を区別しない。ポータル一覧への表示には別途カタログの URL またはリンクとの照合がある。
- GitHub 公開一覧からプレリリースを除き、同じリポジトリで公開日時が最新の項目を採用する。バージョンはリリース名を優先し、読み取れない場合にタグ名を使う。標準 `PluginVersion.CompareTo` で公開版が導入済みの版を上回った場合だけ更新通知を出す。[ダウンロード・選択・インストーラー起動](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/3cfac0bab169bfdc51326c44c732ec140e91896b/YukkuriMovieMaker.Plugin.Community/Tool/PluginPortal/PluginPortalViewModel.cs) はホストが担当する。手動ダウンロードは版の大小にかかわらず公開日時で選ぶため、ユーザーの手動操作による旧版導入まで防止できるとは限らない。

## 公開前の確認事項

- 正式版は前の正式版より大きい 3 要素の数字を使う。例としてタグとリリース名をともに `v1.2.3`、DLL の `AssemblyInformationalVersion` を `1.2.3` に揃える。リリース名に YMM4 の版や日付を先に入れない。過去版の再公開や同じリリースへの複数の .ymme 添付を避ける。
- 試験用は `v1.2.3-rc.1` のように明示し、GitHub のプレリリース指定も有効にする。草稿を正式版に切り替えるのはリリース承認後のみ。4.58.0.0 の比較器では `1.2.3` は `1.2.3-rc.1` より小さい。数値が同じ RC から正式版への移行は手動になる。版を偽装したり独自の比較器で補ったりしない。

## 再現試験

`PortalUpdateTests` ではデバイスを開かず本番の `IPlugin` 実装から URL と導入版を取得する。次の追加試験は PowerShell 7.7 で別プロセスを使う。引数は試験用 YMM4 のルートと、検査対象の .NET 11 版 DLL。

```powershell
pwsh -NoProfile -File ./tests/Test-PortalUpdate.ps1 -Ymm4Dir $ymm4 -PluginDll $dll
```

4.58.0.0 の Community DLL に合成カタログ・公開一覧を渡して9項目を試験した。候補版と既存 v0.1.0、新版、同版、旧版、タグによる判定、公開日優先、プレリリース除外、別リポジトリ、同一数値の RC から正式版の判定が期待どおりだった。内部型の参照はこの試験専用。YMM4 画面、実際の通知、ダウンロード、上書きインストール、再起動後の設定維持は別途受入が必要。
