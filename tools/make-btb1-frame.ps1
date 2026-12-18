# Builds BTB1's widescreen side frames (core/assets/btb1_frame_left.png, _right.png) from the game's own
# wood: the blank plank in StoreMaterial.png (the board behind its MORE/GO/OKAY buttons), stacked as slats.
# Output size 128 x 922 matches one 16:9 side strip (strip = (16/9 - 3/2) / 2 of the height wide).
param([string]$Root = 'C:\Users\ilove\pvz-wiiu-port\btb')
Add-Type -AssemblyName System.Drawing
$src = Join-Path $Root 'work\btb1\export\ExportedProject\Assets\Texture2D\StoreMaterial.png'
$outDir = Join-Path $Root 'core\assets'
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$W = 128; $H = 922; $BH = 40
$sheet = [Drawing.Bitmap]::FromFile($src)
$plank = $sheet.Clone((New-Object Drawing.Rectangle 210, 293, 128, $BH), [Drawing.Imaging.PixelFormat]::Format32bppArgb)
$sheet.Dispose()
# Plank pixels into an array once (GetPixel per output pixel would be slow).
$pp = New-Object 'int[]' ($W * $BH)
for ($y = 0; $y -lt $BH; $y++) { for ($x = 0; $x -lt $W; $x++) { $pp[$y * $W + $x] = $plank.GetPixel($x, $y).ToArgb() } }
$plank.Dispose()
$rng = New-Object System.Random 1234
$px = New-Object 'int[]' ($W * $H)
$y0 = 0
while ($y0 -lt $H) {
    $fx = $rng.Next(2) -eq 1; $fy = $rng.Next(2) -eq 1
    $k = 0.9 + $rng.NextDouble() * 0.18
    for ($j = 0; $j -lt $BH -and ($y0 + $j) -lt $H; $j++) {
        $sy = if ($fy) { $BH - 1 - $j } else { $j }
        for ($x = 0; $x -lt $W; $x++) {
            $sx = if ($fx) { $W - 1 - $x } else { $x }
            $c = [Drawing.Color]::FromArgb($pp[$sy * $W + $sx])
            $m = $k
            if ($j -lt 2 -or $j -ge $BH - 2) { $m = $m * 0.5 }   # dark gap between slats
            $r = [Math]::Min(255, [int]($c.R * $m)); $g = [Math]::Min(255, [int]($c.G * $m)); $b = [Math]::Min(255, [int]($c.B * $m))
            $px[($y0 + $j) * $W + $x] = [Drawing.Color]::FromArgb(255, $r, $g, $b).ToArgb()
        }
    }
    $y0 += $BH
}
# Left frame: the room is on the right edge. Inner shadow 28 px, a dark 3 px rim, slight outer darkening.
function Write-Frame([string]$path, [bool]$roomOnRight) {
    $bmp = New-Object Drawing.Bitmap $W, $H, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    for ($y = 0; $y -lt $H; $y++) {
        for ($x = 0; $x -lt $W; $x++) {
            $c = [Drawing.Color]::FromArgb($px[$y * $W + $x])
            $d = if ($roomOnRight) { $W - 1 - $x } else { $x }   # distance from the room edge
            $o = $W - 1 - $d                                       # distance from the screen edge
            $m = 1.0
            if ($d -lt 3) { $m = 0.18 }
            elseif ($d -lt 31) { $t = ($d - 3) / 28.0; $m = 0.35 + 0.65 * $t * $t * (3 - 2 * $t) }
            if ($o -lt 10) { $m = $m * (0.75 + 0.025 * $o) }
            $bmp.SetPixel($x, $y, [Drawing.Color]::FromArgb(255, [int]($c.R * $m), [int]($c.G * $m), [int]($c.B * $m)))
        }
    }
    $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
Write-Frame (Join-Path $outDir 'btb1_frame_left.png') $true
Write-Frame (Join-Path $outDir 'btb1_frame_right.png') $false
Get-ChildItem $outDir -Filter 'btb1_frame_*.png' | Select-Object Name, Length
