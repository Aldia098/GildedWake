# Build and validate an independent, unpack-and-load CN development kit.
[CmdletBinding()]
param(
    [string]$DalamudHome = $env:DALAMUD_HOME,
    [string]$OfflineSource,
    [string]$SqPack,
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
if (-not $DalamudHome) { $DalamudHome = Join-Path $env:APPDATA 'XIVLauncherCN\addon\Hooks\dev' }
$DalamudHome = (Resolve-Path -LiteralPath $DalamudHome).Path
if ($SqPack) { $SqPack = (Resolve-Path -LiteralPath $SqPack).Path }
if ($OfflineSource) { $OfflineSource = (Resolve-Path -LiteralPath $OfflineSource).Path }
if ($OutputDirectory) { $OutputDirectory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory) }
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & ./tools/verify.ps1 -DalamudHome $DalamudHome -OfflineSource $OfflineSource -SqPack $SqPack
    $release = (Resolve-Path 'GildedWake/bin/Release').Path
    $version = (Get-Content -LiteralPath (Join-Path $release 'GildedWake.json') -Raw | ConvertFrom-Json).AssemblyVersion
    if ($version -notmatch '^\d+\.\d+\.\d+\.\d+$') { throw 'Invalid version number' }
    if (-not $OutputDirectory) { $OutputDirectory = Join-Path $PWD "artifacts/kit-$version" }
    $null = [IO.Directory]::CreateDirectory($OutputDirectory)
    $package = Join-Path $OutputDirectory "金碟夜航-$version-实测.zip"
    $folder = Join-Path $OutputDirectory 'GildedWake'
    if ((Test-Path -LiteralPath $folder) -or (Test-Path -LiteralPath $package)) {
        throw 'A kit already exists. Select a new -OutputDirectory to preserve it.'
    }

    [IO.File]::Copy((Join-Path $release 'GildedWake/latest.zip'), $package)
    $zip = [IO.Compression.ZipFile]::Open($package, [IO.Compression.ZipArchiveMode]::Update)
    try {
        foreach ($item in @(
            @('GildedWake/Icon.png', 'images/icon.png'),
            @('docs/实测说明.txt', '实测说明.txt')
        )) {
            if ($null -eq $zip.GetEntry($item[1])) {
                $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Resolve-Path -LiteralPath $item[0]).Path, $item[1])
            }
        }
    } finally { $zip.Dispose() }
    [IO.Compression.ZipFile]::ExtractToDirectory($package, $folder)
    foreach ($item in @('GildedWake.dll','GildedWake.Navigation.dll','GildedWake.json','images/icon.png')) {
        if ((Get-FileHash -LiteralPath (Join-Path $folder $item)).Hash -ne
            (Get-FileHash -LiteralPath (Join-Path $release $item)).Hash) { throw "Build mismatch: $item" }
    }
    if (-not $SqPack) { $SqPack = '-' }
    & dotnet tests/Standalone/bin/Release/net10.0-windows/Standalone.dll $package $DalamudHome $SqPack $folder
    if ($LASTEXITCODE) { throw 'Extracted package did not pass isolated loading' }
    Write-Host "Verified $package"
    Write-Host "Load $(Join-Path $folder 'GildedWake.dll')"
    Write-Host "SHA256 $((Get-FileHash -LiteralPath $package).Hash)"
} finally {
    Pop-Location
}
