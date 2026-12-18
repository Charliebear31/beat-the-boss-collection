# Rust core (wasm32-wasip1) -> btb\gen\btb*.c with wasm2c, plus the console patches.
# Usage: . .\build-core.ps1 [-Debug]
param([switch]$Debug)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\env.ps1"

$profile = if ($Debug) { 'debug' } else { 'release' }
Push-Location "$BTB\core"
try {
    $cargoArgs = @('build', '--target', 'wasm32-wasip1')
    if (-not $Debug) { $cargoArgs += '--release' }
    $ErrorActionPreference = 'Continue'
    cargo @cargoArgs 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match '^(error|warning)|-->|Finished' }
    $ErrorActionPreference = 'Stop'
    if ($LASTEXITCODE -ne 0) { throw "cargo failed" }
} finally { Pop-Location }

$wasm = "$BTB\core\target\wasm32-wasip1\$profile\btb_core.wasm"
$gen = "$BTB\gen"
$stamp = "$gen\btb.h"
if (-not (Test-Path $stamp) -or (Get-Item $wasm).LastWriteTime -gt (Get-Item $stamp).LastWriteTime) {
    if (-not (Test-Path $gen)) { New-Item -ItemType Directory $gen | Out-Null }
    & "$bt\wabt-build\wasm2c.exe" $wasm -n btb --num-outputs 8 -o "$gen\btb.c"
    if ($LASTEXITCODE -ne 0) { throw "wasm2c failed" }
    & "$PSScriptRoot\patch-wasm2c.ps1" -Impl "$gen\btb-impl.h"
    "wasm2c: regenerated C"
}
