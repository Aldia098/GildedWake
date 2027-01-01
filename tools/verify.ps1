# Run on Windows with .NET 10, the local Dalamud API 15 developer files, and PowerShell 7.
# All tests use offline inputs. No client processes are opened or modified.
[CmdletBinding()]
param(
    [string]$DalamudHome = $env:DALAMUD_HOME,
    [string]$OfflineSource,
    [string]$SqPack
)

$ErrorActionPreference = 'Stop'
if (-not $DalamudHome) { $DalamudHome = Join-Path $env:APPDATA 'XIVLauncherCN\addon\Hooks\dev' }
if (-not (Test-Path -LiteralPath (Join-Path $DalamudHome 'Dalamud.dll'))) {
    throw 'Set DALAMUD_HOME to the folder containing Dalamud.dll.'
}

function Invoke-DotNetStep {
    & dotnet @args
    if ($LASTEXITCODE) { throw "Failed to run dotnet $($args[0]) $($args[1])" }
}

$originalHome = $env:DALAMUD_HOME
$env:DALAMUD_HOME = (Resolve-Path -LiteralPath $DalamudHome).Path
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $buildFlags = @('-m:1', "-p:DalamudLibPath=$env:DALAMUD_HOME/", '-p:UseSharedCompilation=false')
    $restoreFlags = @()
    if ($OfflineSource) { $restoreFlags = @('--source', $OfflineSource, '-p:NuGetAudit=false') }
    $project = 'GildedWake/GildedWake.csproj'
    $tests = 'Arrival','ChocoboPlannerTests','ChocoboRaceDodgeTests','Leap','Rescue','Starry','Standalone'
    $tools = 'GuideFixtures','RescueMaps'
    $target = 'GildedWake/bin/Release'
    $artifacts = Join-Path $PWD 'artifacts'
    $null = New-Item -ItemType Directory -Force -Path $artifacts

    foreach ($file in @($project) + @($tests + $tools | ForEach-Object { "tests/$_/$_.csproj" })) {
        Invoke-DotNetStep restore $file @restoreFlags @buildFlags --verbosity quiet
        Invoke-DotNetStep build $file -c Release --no-restore @buildFlags --verbosity quiet
    }

    $dll = (Resolve-Path "$target/GildedWake.dll").Path
    $metadata = Get-Content "$target/GildedWake.json" -Raw | ConvertFrom-Json
    $assembly = [System.Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
    if ($metadata.InternalName -cne 'GildedWake' -or $metadata.AssemblyVersion -ne $assembly.GetName().Version.ToString() -or
        $metadata.DalamudApiLevel -ne 15 -or $assembly.GetName().Name -cne 'GildedWake') {
        throw 'Unexpected plugin identity or version.'
    }
    # The visual test harness uses the same native view classes as the plugin.
    $testDll = (Resolve-Path 'tests/Starry/bin/Release/net10.0-windows/Starry.dll').Path
    $testAssembly = [System.Reflection.Assembly]::Load([IO.File]::ReadAllBytes($testDll))
    if ($testAssembly.GetName().Version -ne $assembly.GetName().Version) { throw 'Native UI tests are on a different build.' }
    $font = [Convert]::ToBase64String([IO.File]::ReadAllBytes((Resolve-Path 'preview/src/Guide.woff').Path))
    foreach ($layout in '像素导览','全景横幅') {
        $html = Get-Content "preview/金碟夜航-$layout.html" -Raw -Encoding UTF8
        if (-not $html.Contains("version:'$($metadata.AssemblyVersion)'") -or -not $html.Contains("font/woff;base64,$font")) {
            throw "Refresh the $layout preview with the matching version and pixel font."
        }
    }
    $resources = $assembly.GetManifestResourceNames()
    # Compare the exact graphics and jump fixtures rendered by the offline
    # tests to those in the shipped DLL, including the new header emblem.
    $images = @($resources -like 'Starry.*.png') + 'Starry.leap-samples.json' + 'Starry.Guide.pixels'
    if (Compare-Object ($images -like '*.png') ($testAssembly.GetManifestResourceNames() -like 'Starry.*.png') -CaseSensitive) {
        throw 'The plugin and the UI tests do not contain the same images.'
    }
    foreach ($name in $images) {
        $live = $assembly.GetManifestResourceStream($name)
        $reference = $testAssembly.GetManifestResourceStream($name)
        try {
            if (!$live -or !$reference -or (Get-FileHash -InputStream $live).Hash -ne (Get-FileHash -InputStream $reference).Hash) {
                throw "Image or fixture mismatch in plugin and test harness: $name"
            }
        } finally {
            if ($live) { $live.Dispose() }
            if ($reference) { $reference.Dispose() }
        }
    }
    foreach ($expectation in @(
        @('Starry.*.png',239), @('Starry.gil.png',1), @('Starry.insignia.png',1), @('Starry.leap-samples.json',1), @('Saucy.Leap.*.nav',27), @('Saucy.Rescue.*.nav',4),
        @('Saucy.Resources.*.resources',7), @('Starry.Guide.ttf',1)
    )) {
        if (@($resources -like $expectation[0]).Count -ne $expectation[1]) {
            throw "Unexpected resource count for $($expectation[0])"
        }
    }
    $zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path "$target/GildedWake/latest.zip").Path)
    try {
        $files = @($zip.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
        foreach ($file in @('GildedWake.dll','GildedWake.json','GildedWake.Navigation.dll','ZstdSharp.dll',
               'licenses/MappingTheRealm-AGPL.md','licenses/Questionable-AGPL.md','licenses/BossMod-BSD-3-Clause.md',
               'licenses/AutoRetainer-BSD-3-Clause.md','licenses/NAudio-MIT.md','licenses/ECommons-MIT.md',
               'licenses/ZstdSharp-MIT.md','ECommons.dll','NAudio.dll',
               'zh-Hans/GildedWake.resources.dll','licenses/LICENSE','licenses/LICENSE-FusionPixel.txt',
               'licenses/NOTICE.md','licenses/Saucy-BSD-3-Clause.md','licenses/THIRD-PARTY.md',
               'licenses/Genesis-LICENSE.txt','licenses/PunishLib-LICENCE.md','Games/Leap/NOTICE.md',
               'Games/Leap/LICENSE-AGPL-3.0.txt','Sounds/星砂.mp3','Sounds/微风.mp3','Sounds/叩木.mp3')) {
            if ($file -cnotin $files) { throw "Packaged file missing: $file" }
        }
        if (@($files -like 'Games/ChocoboRacing/Routes/*.json').Count -ne 23 -or 'Saucy.dll' -in $files) {
            throw 'Incorrect course assets or plugin identity.'
        }
    } finally { $zip.Dispose() }

    if ((Get-FileHash 'GildedWake/Icon.png').Hash -ne (Get-FileHash "$target/GildedWake/images/icon.png").Hash) {
        throw 'Launcher icon mismatch.'
    }
    Write-Host "Package verified. GildedWake $($metadata.AssemblyVersion) API 15"

    foreach ($name in $tests) {
        $parameters = @()
        if ($name -in 'Leap','Rescue') { $parameters = @($dll) }
        if ($name -eq 'Standalone') {
            $parameters = @((Resolve-Path "$target/GildedWake/latest.zip").Path, $env:DALAMUD_HOME)
            if ($SqPack) { $parameters += (Resolve-Path -LiteralPath $SqPack).Path }
        }
        if ($name -eq 'Starry') {
            $parameters = @((Join-Path $artifacts 'native'), (Resolve-Path 'preview/src/fixtures.json').Path)
        }
        Invoke-DotNetStep run --project "tests/$name/$name.csproj" -c Release --no-build -- @parameters
        if ($name -eq 'Starry') {
            foreach ($mode in '--audit','--travel','--gauge-layout','--statistics') {
                $checks = $parameters + @($mode)
                if ($mode -ne '--statistics') { $checks += '--no-images' }
                Invoke-DotNetStep run --project "tests/$name/$name.csproj" -c Release --no-build -- @checks
            }
        }
    }
    if ($SqPack) {
        Invoke-DotNetStep run --project tests/GuideFixtures/GuideFixtures.csproj -c Release --no-build -- $SqPack --verify-package "$target/GildedWake/latest.zip"
    }
    Write-Host "All $($tests.Count) offline suites passed."
} finally {
    $env:DALAMUD_HOME = $originalHome
    Pop-Location
}
