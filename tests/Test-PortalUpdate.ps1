#requires -Version 7.7
# Offline integration probe for the YMM4 4.58 community portal. Run in a fresh pwsh process.
param(
    [Parameter(Mandatory)][string]$Ymm4Dir,
    [Parameter(Mandatory)][string]$PluginDll
)
$ErrorActionPreference = 'Stop'
$api = [Reflection.Assembly]::LoadFrom((Join-Path $Ymm4Dir 'YukkuriMovieMaker.Plugin.dll'))
$community = [Reflection.Assembly]::LoadFrom((Join-Path $Ymm4Dir 'YukkuriMovieMaker.Plugin.Community.dll'))
$plugin = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $PluginDll).Path)
$tool = $plugin.GetType('YMMKeyboardPlugin.Plugin.MyToolPlugin', $true)
# PortalUpdateTests checks the real IPlugin getter. Avoid constructing input devices here.
$updaterType = $api.GetType('YukkuriMovieMaker.Plugin.Update.GitHubReleasesPluginUpdater`1', $true)
$updater = [Activator]::CreateInstance($updaterType.MakeGenericType($tool), [object[]]@('hazimeyou','YMMKeyboard'))
$checker = $community.GetType('YukkuriMovieMaker.Plugin.Community.Tool.PluginPortal.Model.PluginUpdateChecker', $true)
$installedType = $checker.GetNestedType('InstalledUpdater', 'NonPublic')
$check = $checker.GetMethod('CheckWithReleaseList', [Reflection.BindingFlags]'NonPublic,Static')
if (!$check -or !$installedType) { throw 'Community portal test contract changed. Review before accepting this host.' }
$catalog = [YukkuriMovieMaker.Plugin.Update.PluginCatalogItem]@{
    Name = 'YMMKeyboard'
    Url = 'https://github.com/hazimeyou/YMMKeyboard'
}

function New-PortalSummary([string]$Title, [int]$Day, [bool]$Preview = $false, [string]$Repo = 'YMMKeyboard') {
    [YukkuriMovieMaker.Plugin.Update.GitHubReleasesPluginSummary]@{
        User = 'hazimeyou'
        Repo = $Repo
        Name = $Title
        TagName = if ($Title -eq 'YMMKeyboard') { 'v2.0.1' } else { $Title }
        PublishedAt = ([datetime]'2026-01-01').AddDays($Day)
        Prerelease = $Preview
        FileName = 'YMMKeyboardPlugin.ymme'
    }
}

function Test-PortalStatus([string]$Case, [string]$Installed, [object[]]$Summaries,
                          [string]$Latest, [bool]$Expected) {
    $current = $updater.CurrentVersion
    if ($Installed -and ![YukkuriMovieMaker.Plugin.Update.PluginVersion]::TryParse($Installed, [ref]$current)) {
        throw "Invalid test version $Installed"
    }
    $installedList = [Array]::CreateInstance($installedType, 1)
    $installedList[0] = [Activator]::CreateInstance($installedType,
        [object[]]@($catalog.Name, $updater, $updater.PluginUrl, $current))
    $parameters = [object[]]@(
        [YukkuriMovieMaker.Plugin.Update.PluginCatalogItem[]]@($catalog),
        [YukkuriMovieMaker.Plugin.Update.GitHubReleasesPluginSummary[]]$Summaries,
        $installedList,
        $null
    )
    $status = $check.Invoke($null, $parameters)[$catalog]
    if (!$status.InstalledVersion -or $current.CompareTo($status.InstalledVersion) -ne 0 -or
        $status.HasUpdate -ne $Expected -or [string]$status.LatestVersion.Version -ne $Latest) {
        throw "$Case failed: $status"
    }
    "PASS $Case (latest=$Latest update=$Expected)"
}

"Assembly version: $($updater.CurrentVersion.Version) $($updater.CurrentVersion.Suffix)"
Test-PortalStatus 'candidate vs published v0.1.0' '' @((New-PortalSummary 'v0.1.0' 1)) '0.1.0' $false
Test-PortalStatus 'newer stable' '2.0.0' @((New-PortalSummary 'v2.1.0' 1)) '2.1.0' $true
Test-PortalStatus 'same stable' '2.0.0' @((New-PortalSummary 'v2.0.0' 1)) '2.0.0' $false
Test-PortalStatus 'older stable' '2.0.0' @((New-PortalSummary 'v1.9.9' 1)) '1.9.9' $false
Test-PortalStatus 'tag fallback' '2.0.0' @((New-PortalSummary 'YMMKeyboard' 1)) '2.0.1' $true
Test-PortalStatus 'latest by date' '2.0.0' @(
    (New-PortalSummary 'v2.2.0' 1)
    (New-PortalSummary 'v2.1.0' 2)
    (New-PortalSummary 'v2.3.0-rc.1' 3 $true)
) '2.1.0' $true
Test-PortalStatus 'preview excluded' '2.0.0' @((New-PortalSummary 'v3.0.0' 1 $true)) '' $false
Test-PortalStatus 'different repository' '2.0.0' @((New-PortalSummary 'v3.0.0' 1 $false 'other')) '' $false
Test-PortalStatus 'same numeric version from RC' '2.0.0-rc.1' @((New-PortalSummary 'v2.0.0' 1)) '2.0.0' $false
