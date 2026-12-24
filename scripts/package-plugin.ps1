#requires -Version 7.2
# pwsh ./scripts/package-plugin.ps1 -Ymm4Dir <refs> -Version 0.2.0-rc.1 -OutputDir artifacts/net11
# Use -LegacyYmm4 and a separate output directory for a manual 4.57 build.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Ymm4Dir,
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$OutputDir,
    [switch]$LegacyYmm4
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$plugin = Join-Path $root 'ymm-plugin/src/YMMKeyboardPlugin'
$refs = (Resolve-Path -LiteralPath $Ymm4Dir).ProviderPath
$hostVersion = [version](Get-Item -LiteralPath (Join-Path $refs 'YukkuriMovieMaker.dll')).VersionInfo.FileVersion
$hostMinor = if ($LegacyYmm4) { 57 } else { 58 }
$net = if ($LegacyYmm4) { 10 } else { 11 }
if ($hostVersion.Major -ne 4 -or $hostVersion.Minor -ne $hostMinor) {
    throw "Expected YMM4 4.$hostMinor.x references for .NET $net, found $hostVersion"
}
if ($Version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*)?$') {
    throw 'Expected a three-part version such as 1.2.3 or 1.2.3-rc.1 (no v prefix or build metadata)'
}
$destination = Join-Path $OutputDir 'YMMKeyboardPlugin.ymme'
if (Test-Path -LiteralPath $destination) { throw "Refusing to overwrite $destination" }

# Keep publish output isolated even when a local build includes extra files.
$scratch = Join-Path $root ("artifacts/build-" + [guid]::NewGuid().ToString('N'))
$publish = Join-Path $scratch 'plugin'
dotnet publish (Join-Path $plugin 'YMMKeyboardPlugin.csproj') -c Release -r win-x64 --self-contained false `
    -p:DeployToYmm4=false "-p:LegacyYmm4=$LegacyYmm4" "-p:YMM4DirPath=$refs" "-p:Version=$Version" `
    -p:DebugSymbols=false -p:DebugType=None --artifacts-path $scratch -o $publish
if ($LASTEXITCODE -ne 0) { throw "Plugin publish failed ($LASTEXITCODE)" }

$files = [ordered]@{}
foreach ($name in 'YMMKeyboardPlugin.dll','YMMKeyboardPlugin.deps.json','HidSharp.dll','System.IO.Ports.dll') {
    $files[$name] = (Get-Item -LiteralPath (Join-Path $publish $name)).FullName
}
$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($files['YMMKeyboardPlugin.dll'])
if ($info.ProductVersion -cne $Version) { throw "Unexpected informational version: $($info.ProductVersion)" }
$deps = Get-Content -Raw -LiteralPath $files['YMMKeyboardPlugin.deps.json'] | ConvertFrom-Json -AsHashtable
$runtime = $deps.runtimeTarget.name
if ($runtime -ne ".NETCoreApp,Version=v$net.0/win-x64") { throw "Unexpected publish target: $runtime" }
$ports = $deps.targets[$runtime].GetEnumerator() | Where-Object Key -Like 'System.IO.Ports/*'
if (!$ports -or !($ports.Value.runtime.Keys -like 'runtimes/win/lib/*/System.IO.Ports.dll')) {
    throw 'Missing Windows System.IO.Ports runtime asset'
}
$files['LICENSE'] = Join-Path $root 'LICENSE'
$files['THIRD_PARTY_NOTICES.md'] = Join-Path $root 'THIRD_PARTY_NOTICES.md'
$files['README.md'] = Join-Path $plugin 'README.md'
foreach ($license in Get-ChildItem -LiteralPath (Join-Path $root 'third_party_licenses') -File -Filter '*.txt' | Sort-Object Name) {
    $files["third_party_licenses/$($license.Name)"] = $license.FullName
}

# Stable ZIP entry order and timestamps. Copy the completed archive without overwriting.
$archive = Join-Path $scratch 'plugin.zip'
$zip = [IO.Compression.ZipFile]::Open($archive, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files.GetEnumerator()) {
        $entry = $zip.CreateEntry($file.Key)
        $entry.LastWriteTime = [DateTimeOffset]::new(2000, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
        $stream = $entry.Open()
        try { $stream.Write([IO.File]::ReadAllBytes($file.Value)) }
        finally { $stream.Dispose() }
    }
} finally {
    $zip.Dispose()
}
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
[IO.File]::Copy($archive, $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($destination), $false)
Get-FileHash -Algorithm SHA256 -LiteralPath $destination
