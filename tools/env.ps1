# Dot-source: Rust (buildtools\rustup + cargo, host x86_64-pc-windows-gnullvm), llvm-mingw linker, .NET 8 SDK.
# $BTB = the folder holding this tools\ (btb\);
# buildtools\ is found by walking up from there.
$BTB = Split-Path -Parent $PSScriptRoot
$bt = $null
$d = $BTB
while ($d) {
    if (Test-Path (Join-Path $d 'buildtools\cargo')) { $bt = Join-Path $d 'buildtools'; break }
    $d = Split-Path -Parent $d
}
if (-not $bt) { throw "env.ps1: no buildtools\ above $BTB" }
$env:RUSTUP_HOME = "$bt\rustup"
$env:CARGO_HOME = "$bt\cargo"
$env:DOTNET_ROOT = "$bt\dotnet-sdk"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
# btb_core uses unstable features (arbitrary_self_types etc., see core/src/engine/gc.rs).
$env:RUSTC_BOOTSTRAP = '1'
$env:PATH = "$bt\cargo\bin;$bt\llvm-mingw-20261006-ucrt-x86_64\bin;$bt\dotnet-sdk;$bt\mingit\cmd;$bt\cmake-4.4.4-windows-x86_64\bin;$bt\ninja;$env:PATH"
