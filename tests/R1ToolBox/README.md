# R1 方式Cの回帰試験

PowerShell 7、Windows Desktop SDK 11。製品やYMM4を起動せず、毎回専用の一時ディレクトリで実行する。$refs は docs/r0/verification.md の $r と同じ構成の4.58.0.0参照と公式v4 DLL、$old はv3のToolBox.dllのフルパス。tests/R1ToolBox で実行。

```powershell
$t = (New-Item -Type Directory (Join-Path $env:TEMP ([guid]::NewGuid()))).FullName
dotnet build Addon -p:RefsDir=$refs -o "$t\addon"
dotnet build -p:DeployToYmm4=false -p:RefsDir=$refs -o "$t\host"
& "$t\host\YMMKeyboard.R1.Verify.exe" "$t\addon\R1Ping.dll"
$negative = New-Item -Type Directory "$t\negative"
Copy-Item "$t\host\*" $negative -Recurse -Exclude ToolBox.dll,user,settings
& "$negative\YMMKeyboard.R1.Verify.exe" --missing
Copy-Item $old $negative
& "$negative\YMMKeyboard.R1.Verify.exe"
```

製品DLLを参照し、通常51件、WPF割当保存、未導入・旧版の設定保持と入力診断、合成HIDからテスト用実行先への転送、実 AddonLoader による登録と解除、アドオンのテスト専用操作、合成対象切替、再入・二重・別スレッド・解除後の拒否を検証する。登録解除は一覧からの消失まで。GC完了は検証しない。起動プロセス終了でToolBoxのwatcherも終了する。実ホストの対象取得、パネル状態、編集完了は検証範囲外。アドオンを本番に配置しない。
