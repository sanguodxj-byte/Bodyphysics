$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$CsprojPath  = Join-Path $ProjectRoot "Source\RatkinMihoEarTailSway\RatkinMihoEarTailSway.csproj"
$TargetMod   = "D:\Steam\steamapps\common\RimWorld\Mods\Bodyphysics"

dotnet build $CsprojPath -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (Test-Path -LiteralPath $TargetMod) {
    $pfidPath = Join-Path $TargetMod "About\PublishedFileId.txt"
    $savedPfid = $null
    if (Test-Path -LiteralPath $pfidPath) {
        $savedPfid = Get-Content -LiteralPath $pfidPath -Raw
    }

    foreach ($sub in @("About", "Defs", "Languages")) {
        $src = Join-Path $ProjectRoot $sub
        $dst = Join-Path $TargetMod $sub
        if (Test-Path -LiteralPath $src) {
            if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Recurse -Force }
            Copy-Item -LiteralPath $src -Destination $dst -Recurse -Force
        }
    }

    if ($null -ne $savedPfid) {
        Set-Content -LiteralPath $pfidPath -Value $savedPfid.Trim() -Encoding ascii -NoNewline
    }

    $verDst = Join-Path $TargetMod "1.7"
    $asmDst = Join-Path $TargetMod "1.7\Assemblies"
    if (Test-Path -LiteralPath $verDst) {
        Remove-Item -LiteralPath $verDst -Recurse -Force
    }
    New-Item -ItemType Directory -Path $asmDst -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $ProjectRoot "1.7\Assemblies\RatkinMihoEarTailSway.dll") -Destination $asmDst -Force

    Copy-Item -LiteralPath (Join-Path $ProjectRoot "LoadFolders.xml") -Destination (Join-Path $TargetMod "LoadFolders.xml") -Force

    Write-Host "[OK] Built and synced cleanly to: $TargetMod (About / Defs / Languages / 1.7 DLL / LoadFolders.xml)"
} else {
    $dllPath = Join-Path $ProjectRoot "1.7\Assemblies\RatkinMihoEarTailSway.dll"
    Write-Host "[OK] Release built: $dllPath (Target $TargetMod not found; run mods_guard.ps1 new-mod Bodyphysics first)"
}
