# Single-file PC build: copies the exe and appends every file of a data folder to it as a read-only pack
# (host/jg_core.c jg_core_pack_open reads it). Paths in the pack are relative to the exe's folder ("data/...").
# Layout: [exe][file bytes...][index][footer]; index entry = u16 name length, UTF-8 name, u64 offset, u64 size;
# footer = u64 index offset, u32 count, u32 0, "BTBPACK1".
param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$Data,
    [Parameter(Mandatory)][string]$Out,
    # File names (relative to Data, '/' separated) left out of the pack, e.g. btb3.pak while BTB3 is "coming soon".
    [string[]]$Exclude = @()
)
$ErrorActionPreference = 'Stop'
$exePath = (Resolve-Path $Exe).Path
$dataPath = (Resolve-Path $Data).Path.TrimEnd('\')
$outPath = [System.IO.Path]::GetFullPath($Out)
if ($outPath -eq $exePath) { throw "Out must differ from Exe" }
$files = Get-ChildItem -LiteralPath $dataPath -Recurse -File | Sort-Object FullName |
    Where-Object { $Exclude -notcontains $_.FullName.Substring($dataPath.Length + 1).Replace('\', '/') }
if ($files.Count -eq 0) { throw "no files in $dataPath" }
$prefix = Split-Path $dataPath -Leaf   # "data"

$fs = [System.IO.File]::Create($outPath)
try {
    $src = [System.IO.File]::OpenRead($exePath); $src.CopyTo($fs); $src.Dispose()
    $index = New-Object System.Collections.Generic.List[object]
    foreach ($f in $files) {
        $rel = $prefix + '/' + $f.FullName.Substring($dataPath.Length + 1).Replace('\', '/')
        $off = $fs.Position
        $in = [System.IO.File]::OpenRead($f.FullName); $in.CopyTo($fs); $in.Dispose()
        $index.Add(@($rel, [uint64]$off, [uint64]$f.Length))
    }
    $ioff = [uint64]$fs.Position
    $w = New-Object System.IO.BinaryWriter $fs
    foreach ($e in $index) {
        $nb = [System.Text.Encoding]::UTF8.GetBytes($e[0])
        $w.Write([uint16]$nb.Length); $w.Write($nb); $w.Write([uint64]$e[1]); $w.Write([uint64]$e[2])
    }
    $w.Write($ioff); $w.Write([uint32]$index.Count); $w.Write([uint32]0)
    $w.Write([System.Text.Encoding]::ASCII.GetBytes('BTBPACK1'))
    $w.Flush()
    "packed $($index.Count) files into $outPath ($([math]::Round($fs.Length / 1MB, 1)) MB)"
} finally { $fs.Dispose() }
