# Tests, PC build, single-file pack (btb\run\data appended to the exe) and install to the Desktop copy once the
# game there is closed. Usage: .\tools\install-pc.ps1 [-NoTests]
#   -PackOnly: data-only change, repack the last built btbpc.exe (no tests, no build).
param([switch]$NoTests, [switch]$PackOnly)
$ErrorActionPreference = 'Stop'
$BTBDIR = (Resolve-Path "$PSScriptRoot\..").Path
$PCDIR = 'C:\Users\ilove\Desktop\Beat the Boss Collection (PC)'
. "$BTBDIR\tools\env.ps1" | Out-Null
if ($PackOnly) { $NoTests = $true }
if (-not $NoTests) {
    Set-Location "$BTBDIR\core"
    $ErrorActionPreference = 'Continue'
    cargo test --release --lib 2>&1 | Select-String 'test result|error\[|FAILED|panicked' | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { "TESTS FAILED"; exit 1 }
    $ErrorActionPreference = 'Stop'
}
Set-Location $BTBDIR
if (-not $PackOnly) { & "$BTBDIR\tools\build-pc.ps1" }
$newExe = "$BTBDIR\build-pc\Beat the Boss Collection.exe"
& "$BTBDIR\tools\pack-exe.ps1" -Exe "$BTBDIR\build-pc\btbpc.exe" -Data "$BTBDIR\run\data" -Out $newExe `
    -Exclude (@('btb3.pak', 'pack_report.txt') + @(Get-ChildItem "$BTBDIR\run\data\launcher" -Filter 'boss_*.png' | ForEach-Object { "launcher/$($_.Name)" }))   # boss_*: launcher bosses removed (user); BTB3 is "coming soon" (not startable yet): put btb3.pak back when it plays
while ($true) {
    $run = Get-Process btbpc, 'Beat the Boss Collection' -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($PCDIR) }
    if (-not $run) { break }
    "waiting for the game to close..."; Start-Sleep 10
}
Copy-Item -LiteralPath $newExe -Destination "$PCDIR\Beat the Boss Collection.exe" -Force
"installed $(Get-Date)"
