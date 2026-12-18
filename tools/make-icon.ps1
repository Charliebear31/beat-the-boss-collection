# Builds host\pc\btb.ico: the four games' icons (data\launcher\icon1..4.png) in a 2x2 grid,
# as a multi-size .ico (PNG entries 16..256) for the PC exe. Also writes host\pc\btb-icon.png (256 px preview).
param([string]$Launcher = "$PSScriptRoot\..\build-pc\data\launcher")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$launcher = (Resolve-Path $Launcher).Path
$outDir = (Resolve-Path "$PSScriptRoot\..\host\pc").Path
$icons = 1..4 | ForEach-Object { New-Object System.Drawing.Bitmap (Join-Path $launcher "icon$_.png") }

function New-Grid([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $gap = [math]::Max(1, [math]::Round($size / 64))
    $tile = [int](($size - $gap) / 2)
    for ($i = 0; $i -lt 4; $i++) {
        $x = ($i % 2) * ($tile + $gap); $y = [math]::Floor($i / 2) * ($tile + $gap)
        # Rounded tile clip, like an app icon.
        $r = [math]::Max(2, $tile * 0.18)
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddArc($x, $y, $r, $r, 180, 90); $path.AddArc($x + $tile - $r, $y, $r, $r, 270, 90)
        $path.AddArc($x + $tile - $r, $y + $tile - $r, $r, $r, 0, 90); $path.AddArc($x, $y + $tile - $r, $r, $r, 90, 90)
        $path.CloseFigure()
        $g.SetClip($path)
        $g.DrawImage($icons[$i], (New-Object System.Drawing.Rectangle $x, $y, $tile, $tile))
        $g.ResetClip(); $path.Dispose()
    }
    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()
foreach ($s in $sizes) {
    $b = New-Grid $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    if ($s -eq 256) { $b.Save((Join-Path $outDir 'btb-icon.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $b.Dispose()
    $pngs += , $ms.ToArray()
}
$icons | ForEach-Object { $_.Dispose() }

# ICONDIR + ICONDIRENTRY[] + PNG blobs.
$ms = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $ms
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$off = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$off)
    $off += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Flush()
$ico = Join-Path $outDir 'btb.ico'
[System.IO.File]::WriteAllBytes($ico, $ms.ToArray())
"wrote $ico ($($ms.Length) bytes)"
