# Regenerate the skeletons and build them inside the work copy juice\wip\skelgen\core (src\game).
# Usage: tools\skelgen\check.ps1 [-NoGen] [-Native] [-Wasm]   (default: both builds)
param([switch]$NoGen, [switch]$Native, [switch]$Wasm)
. C:\Users\ilove\pvz-wiiu-port\juice\tools\env.ps1
$tool = 'C:\Users\ilove\pvz-wiiu-port\juice\tools\skelgen'
$game = 'C:\Users\ilove\pvz-wiiu-port\juice\wip\skelgen\game'
$dst = 'C:\Users\ilove\pvz-wiiu-port\juice\wip\skelgen\core\src\game'
$core = 'C:\Users\ilove\pvz-wiiu-port\juice\wip\skelgen\core'
if (-not $NoGen) {
    dotnet build "$tool\skelgen.csproj" -c Release -o "$tool\bin\out" -v q -nologo | Select-String ': error ' | ForEach-Object { $_.Line }
    dotnet "$tool\bin\out\skelgen.dll" gen 2>&1 | Select-String 'skelgen: wrote|skelgen: .*failed|Exception' | ForEach-Object { $_.Line }
}
# mirror generated game\ into the work copy (fixed literal paths only)
robocopy $game $dst /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
Set-Location $core
if (-not $Native -and -not $Wasm) { $Native = $true; $Wasm = $true }
if ($Wasm) {
    cmd /c "cargo build --target wasm32-wasip1 --message-format short > `"$core\build-wasm.log`" 2>&1"
    "wasm exit $LASTEXITCODE"
}
if ($Native) {
    cmd /c "cargo build --message-format short > `"$core\build-native.log`" 2>&1"
    "native exit $LASTEXITCODE"
}
