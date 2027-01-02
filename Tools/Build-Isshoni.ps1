[CmdletBinding()]
param([string]$DalamudHome = $env:DALAMUD_HOME, [string]$ActDirectory)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Use-ProjectCache.ps1')
if (!$DalamudHome -or !(Test-Path -LiteralPath (Join-Path $DalamudHome 'Dalamud.dll'))) {
    throw 'Pass the local CN Dalamud SDK directory with -DalamudHome.'
}
$env:DALAMUD_HOME = (Resolve-Path -LiteralPath $DalamudHome).Path
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $out = 'Builds/Isshoni-0210'
    if ($ActDirectory) {
        dotnet build Tools/IsshoniAct/IsshoniAct.csproj -c Release -o "$out/act" "-p:ActDirectory=$ActDirectory" -p:NuGetAudit=false -v:q
        if ($LASTEXITCODE) { throw 'ACT companion build failed.' }
        Write-Output "ACT companion (separate installation): $out/act/Isshoni.ACT.dll"
    }
    $runtime = 'Native/Runtime'
    $package = New-Item -ItemType Directory -Path "$out/plugin" -Force
    dotnet build "$runtime/tests/AnoMech.Tests/AnoMech.Tests.csproj" -c Release --artifacts-path "$out/qa" -p:Use_DalamudPackager=false -p:NuGetAudit=false -v:q
    if ($LASTEXITCODE) { throw 'Runtime build failed.' }
    $bin = "$out/qa/bin/AnoMech/release"
    $manifest = "$runtime/AnoMech/IsshoniBandHelper.json"
    $info = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json
    $assembly = [Reflection.AssemblyName]::GetAssemblyName((Resolve-Path "$bin/IsshoniBandHelper.dll").Path)
    if ($assembly.Name -cne $info.InternalName -or $assembly.Version.ToString() -ne $info.AssemblyVersion) {
        throw 'Assembly and manifest differ.'
    }
    foreach ($item in 'IsshoniBandHelper.dll','IsshoniBandHelper.deps.json','AnoMech.Relay.dll','NAudio.Core.dll','NAudio.WinMM.dll','NVorbis.dll') {
        Copy-Item -LiteralPath "$bin/$item" -Destination $package.FullName
    }
    Copy-Item -LiteralPath $manifest -Destination $package.FullName
    Copy-Item -LiteralPath "$runtime/LICENSE.md" -Destination "$package/LICENSE.AnoMech.md"
    Copy-Item -LiteralPath "$runtime/LICENSE.XIVInTheShell.md" -Destination $package.FullName
    Copy-Item -LiteralPath "$runtime/AnoMech/NOTICE.Isshoni.txt" -Destination "$package/NOTICE.txt"
    Write-Output "Local build only: $package"
} finally { Pop-Location }
