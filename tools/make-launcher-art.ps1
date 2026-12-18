# Builds the collection launcher's art into <out> (default btb\run\data\launcher):
#   bg.png          BTB1's office room (Joe's office), the launcher background
#   icon1..4.png    each game's own app icon from its APK
#   select.mp3      BTB2's "complete" sound (LevelUpPanel.levelUpSound = soundGetItem.mp3)
#   *.png labels    rendered here in a bold orange-with-outline style (titles, COMING SOON, event switches)
# Usage: .\tools\make-launcher-art.ps1 [-Out <dir>]
param([string]$Out = "")
$ErrorActionPreference = 'Stop'
$BTB = Split-Path -Parent $PSScriptRoot
if (-not $Out) { $Out = Join-Path $BTB 'run\data\launcher' }
New-Item -ItemType Directory -Force -Path $Out | Out-Null
Add-Type -AssemblyName System.Drawing

function Copy-Art($src, $name) {
    if (-not (Test-Path -LiteralPath $src)) { throw "missing $src" }
    Copy-Item -LiteralPath $src -Destination (Join-Path $Out $name) -Force
}
Copy-Art (Join-Path $BTB 'work\btb1\export\ExportedProject\Assets\Texture2D\officeJoe.png') 'bg.png'
# BTB1: the user's 512px copy of the BTB1 app icon (the APK only has 96px), btb\art\btb1_icon.png.
Copy-Art (Join-Path $BTB 'art\btb1_icon.png') 'icon1.png'
Copy-Art (Join-Path $BTB 'extract\btb2\com.gamehivecorp.kicktheboss2_x\res\drawable-xxhdpi\app_icon.png') 'icon2.png'
Copy-Art (Join-Path $BTB 'extract\btb3\res\drawable-xxxhdpi-v4\app_icon.png') 'icon3.png'
Copy-Art (Join-Path $BTB 'extract\btb4\com.gamehivecorp.beattheboss4_x\res\mipmap-xxxhdpi-v4\app_icon.png') 'icon4.png'
Copy-Art (Join-Path $BTB 'work\btb2\export\ExportedProject\Assets\Resources\audio\soundGetItem.mp3') 'select.mp3'
# Credits heart: BTB2's hudHeartButton (HUDCollection atlas0_16) with the heart moved 7 px down (no count under
# it here), and BTB2's revive sound (soundRevive1) for its press.
Copy-Art (Join-Path $BTB 'art\btb2_heart.png') 'heart.png'
Copy-Art (Join-Path $BTB 'work\btb2\export\ExportedProject\Assets\Resources\audio\soundRevive1.mp3') 'revive.mp3'
# The games' original app icons (from the APKs) for the info panel; BTB2-4 are the same files as icon2-4.
Copy-Art (Join-Path $BTB 'extract\btb1\res\drawable-xhdpi\app_icon.png') 'iconapk1.png'
Copy-Art (Join-Path $BTB 'extract\btb2\com.gamehivecorp.kicktheboss2_x\res\drawable-xxhdpi\app_icon.png') 'iconapk2.png'
Copy-Art (Join-Path $BTB 'extract\btb3\res\drawable-xxxhdpi-v4\app_icon.png') 'iconapk3.png'
Copy-Art (Join-Path $BTB 'extract\btb4\com.gamehivecorp.beattheboss4_x\res\mipmap-xxxhdpi-v4\app_icon.png') 'iconapk4.png'
# Each game's own Unity splash (APK assets/bin/Data/splash.png), shown while that game loads.
Copy-Art (Join-Path $BTB 'extract\btb1\assets\bin\Data\splash.png') 'splash1.png'
Copy-Art (Join-Path $BTB 'extract\btb2\data_merged\splash.png') 'splash2.png'

# Generated labels and panels are drawn at 2x (sizes below are 1x canvas units); the launcher halves their
# pixel size (collection/launcher.rs load, HIRES), so they stay sharp on big and fullscreen windows.
$HiRes = 2

# A text label: orange gradient fill, dark brown outline, soft drop shadow. Size fits the text.
function New-Label($name, $text, [float]$size, [string]$top = 'FFC233', [string]$bottom = 'F07A00', [string]$edge = '4A2308') {
    $size = $size * $HiRes
    $font = New-Object Drawing.FontFamily 'Arial Black'
    $fmt = [Drawing.StringFormat]::GenericTypographic
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $path.AddString($text, $font, [int][Drawing.FontStyle]::Regular, $size, (New-Object Drawing.PointF 0, 0), $fmt)
    $b = $path.GetBounds()
    $pad = [int]($size * 0.22) + 6
    $w = [int]([Math]::Ceiling($b.Width)) + 2 * $pad
    $h = [int]([Math]::Ceiling($b.Height)) + 2 * $pad
    $m = New-Object Drawing.Drawing2D.Matrix
    $m.Translate($pad - $b.X, $pad - $b.Y)
    $path.Transform($m)
    $bmp = New-Object Drawing.Bitmap $w, $h, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([Drawing.Color]::Transparent)
    $ow = [float]([Math]::Max(3, $size * 0.16))
    # shadow
    $sh = $path.Clone(); $sm = New-Object Drawing.Drawing2D.Matrix; $sm.Translate(0, $size * 0.07); $sh.Transform($sm)
    $sp = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(110, 0, 0, 0)), ($ow * 1.4); $sp.LineJoin = 'Round'
    $g.DrawPath($sp, $sh); $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(110, 0, 0, 0))), $sh)
    # outline + fill
    $pen = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml("#$edge")), $ow; $pen.LineJoin = 'Round'
    $g.DrawPath($pen, $path)
    $r = $path.GetBounds()
    $grad = New-Object Drawing.Drawing2D.LinearGradientBrush $r, ([Drawing.ColorTranslator]::FromHtml("#$top")), ([Drawing.ColorTranslator]::FromHtml("#$bottom")), 90.0
    $g.FillPath($grad, $path)
    $g.Dispose()
    $bmp.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# A rounded panel (card plate / switch pill): fill, border, soft shadow under it.
function New-Panel($name, [int]$w, [int]$h, [int]$rad, [string]$fill, [string]$border, [int]$bw) {
    $w *= $HiRes; $h *= $HiRes; $rad *= $HiRes; $bw *= $HiRes
    $s = 10 * $HiRes
    $bmp = New-Object Drawing.Bitmap ($w + 2 * $s), ($h + 2 * $s), ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([Drawing.Color]::Transparent)
    function RR([float]$x, [float]$y, [float]$ww, [float]$hh, [float]$r) {
        $p = New-Object Drawing.Drawing2D.GraphicsPath
        $p.AddArc($x, $y, 2 * $r, 2 * $r, 180, 90); $p.AddArc($x + $ww - 2 * $r, $y, 2 * $r, 2 * $r, 270, 90)
        $p.AddArc($x + $ww - 2 * $r, $y + $hh - 2 * $r, 2 * $r, 2 * $r, 0, 90); $p.AddArc($x, $y + $hh - 2 * $r, 2 * $r, 2 * $r, 90, 90)
        $p.CloseFigure(); return $p
    }
    for ($i = 6; $i -ge 1; $i--) {
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(14, 0, 0, 0))), (RR ($s - $i + 2) ($s - $i + 6) ($w + 2 * $i - 4) ($h + 2 * $i - 4) ($rad + $i)))
    }
    $p = RR $s $s $w $h $rad
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml("#$fill"))), $p)
    if ($bw -gt 0) { $pen = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml("#$border")), $bw; $g.DrawPath($pen, (RR ($s + $bw / 2) ($s + $bw / 2) ($w - $bw) ($h - $bw) ($rad - $bw / 2))) }
    $g.Dispose()
    $bmp.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

New-Label 'title' 'BEAT THE BOSS' 86
New-Label 'subtitle' 'COLLECTION' 50 'FFFFFF' 'FFE0A0'
for ($i = 1; $i -le 4; $i++) { New-Label "name$i" "BEAT THE BOSS $i" 30 }
New-Label 'soon' 'COMING SOON' 34 'FFFFFF' 'FFD6D6' '7A0000'
# FPS counter (collection/fps.rs, F key): one image per digit plus the label.
for ($d = 0; $d -le 9; $d++) { New-Label "fps_$d" "$d" 26 'FFFFFF' 'D8FFD0' '0A2A0A' }
New-Label 'fps_label' 'FPS' 20 'FFFFFF' 'D8FFD0' '0A2A0A'
New-Label 'events' 'SPECIAL EVENTS' 24 'FFFFFF' 'FFE0A0'
New-Label 'hint' 'PICK A GAME   -   EVENTS: TURN EACH GAME''S SPECIAL EVENTS ON OR OFF' 17 'FFFFFF' 'EEEEEE' '3A1A04'
New-Label 'hint2' 'TAP AN EVENT TO SWITCH IT:   AUTO = BY THE REAL DATE   ON = RUNNING NOW   OFF = NEVER' 15 'FFFFFF' 'EEEEEE' '3A1A04'
New-Label 'events_title' 'SPECIAL EVENTS' 44
New-Label 'evbtn' 'EVENTS' 30 'FFFFFF' 'FFE9C0' '5A2600'
New-Label 'close' 'CLOSE' 26 'FFFFFF' 'FFE9C0' '5A2600'
New-Panel 'panel' 820 560 40 'FFF4DC' '8A5A2B' 10
New-Panel 'button' 230 70 35 'F79A1C' '6A3000' 6
# In-game LEAVE button (BTB1's right side frame, collection/leave.rs): wood-brown like BTB1's tabs.
New-Panel 'leave_btn' 84 46 12 '7A4A22' 'F2D6A0' 4
New-Label 'leave_text' 'LEAVE' 17 'FFF4DC' 'F2D6A0' '3A1A04'
# BTB2 Options panel EXIT sign (the user's art, collection/exit_sign.rs).
Copy-Art (Join-Path $BTB 'art\exit_sign.png') 'exit_sign.png'
New-Panel 'card' 250 250 34 'FFF4DC' '8A5A2B' 8
# Game names (logos cut from the covers) and per-game backgrounds.
& (Join-Path $PSScriptRoot 'make-covers.ps1') -Out $Out
New-Panel 'ribbon' 300 64 14 'D81E1E' '7A0000' 5
New-Panel 'pill' 250 44 22 '3A1A04' 'FFC233' 3
New-Panel 'pill_wide' 360 54 27 '3A1A04' 'FFC233' 3
$events = @(@('btb1.sale', 'WEEKEND SALE'), @('btb1.crown', 'CROWNED BOSS'), @('btb2.promo', 'BONUS GOODIES'), @('btb2.crown', 'CROWNED BOSS'))
foreach ($e in $events) {
    foreach ($m in @(@('auto', 'AUTO', 'FFFFFF', 'D8D8D8'), @('on', 'ON', '9CFF6A', '2FBF2F'), @('off', 'OFF', 'FF8A8A', 'D02020'))) {
        New-Label "ev_$($e[0])_$($m[0])" "$($e[1]): $($m[1])" 17 $m[2] $m[3] '1A0A00'
    }
}
# Settings (gear button, bottom left): collection/settings.rs keys and their values.
New-Label 'settings_title' 'SETTINGS' 44
New-Label 'hint3' 'TAP A SETTING TO CHANGE IT   -   THEY APPLY TO EVERY GAME' 15 'FFFFFF' 'EEEEEE' '3A1A04'
$white = @('FFFFFF', 'D8D8D8'); $green = @('9CFF6A', '2FBF2F'); $red = @('FF8A8A', 'D02020')
$settings = @(
    @('fps', 'FPS LIMIT', @(@('0', 'UNLOCKED', $green), @('30', '30', $white), @('60', '60', $white), @('120', '120', $white), @('144', '144', $white))),
    @('counter', 'FPS COUNTER', @(@('on', 'ON', $green), @('off', 'OFF', $red))),
    @('full', 'FULLSCREEN', @(@('on', 'ON', $green), @('off', 'OFF', $red))),
    @('vol', 'VOLUME', @(@('100', '100%', $green), @('75', '75%', $white), @('50', '50%', $white), @('25', '25%', $white), @('0', 'MUTED', $red)))
)
foreach ($s in $settings) { foreach ($v in $s[2]) { New-Label "set_$($s[0])_$($v[0])" "$($s[1]): $($v[1])" 19 $v[2][0] $v[2][1] '1A0A00' } }
# Game info panel (slides in from the right while a game is hovered): panel, screenshot frame, and per game
# an info block (maker / year / engine) and a short description, wrapped text drawn at 2x.
function New-TextBlock($name, [string[]]$lines, [float]$size, [int]$width, [string]$color = 'FFFFFF', [string]$style = 'Bold', [int]$shadowA = 170) {
    $size *= $HiRes; $width *= $HiRes
    $font = New-Object Drawing.Font 'Arial', $size, ([Drawing.FontStyle]$style), ([Drawing.GraphicsUnit]::Pixel)
    $probe = New-Object Drawing.Bitmap 1, 1; $pg = [Drawing.Graphics]::FromImage($probe)
    $fmt = New-Object Drawing.StringFormat; $fmt.Trimming = 'Word'
    $text = $lines -join "`n"
    $sz = $pg.MeasureString($text, $font, $width, $fmt); $pg.Dispose(); $probe.Dispose()
    $h = [int][Math]::Ceiling($sz.Height) + 6 * $HiRes
    $bmp = New-Object Drawing.Bitmap ($width + 6 * $HiRes), $h, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp); $g.TextRenderingHint = 'AntiAliasGridFit'; $g.Clear([Drawing.Color]::Transparent)
    $rect = New-Object Drawing.RectangleF (2 * $HiRes), (2 * $HiRes), $width, $h
    $shadow = New-Object Drawing.RectangleF (4 * $HiRes), (4 * $HiRes), $width, $h
    $g.DrawString($text, $font, (New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb($shadowA, 0, 0, 0))), $shadow, $fmt)
    $g.DrawString($text, $font, (New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml("#$color"))), $rect, $fmt)
    $g.Dispose(); $bmp.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
New-Panel 'info_panel' 470 610 30 '2A1406' 'FFC233' 4
New-Panel 'shot_frame' 424 244 10 'FFF4DC' '8A5A2B' 3
$info = @(
    # Release month/year: BTB1 Kotaku (Feb 2012), BTB2 Glitchwave (Dec 2012), BTB3 RAWG/Backloggd (Dec 2013),
    # BTB4 Glitchwave (Dec 2015). Days differ between sources, so month/year only.
    @('GAME HIVE CORPORATION', '02/2012', 'UNITY 4.0',
      'The one that started it all. Your boss is waiting in his office: pick up anything from a stapler to a rocket launcher, earn cash with every hit and unlock bigger and crazier weapons.'),
    @('GAME HIVE CORPORATION', '12/2012', 'UNITY 4.5',
      'The boss is back, with new bosses to meet, new places to wreck and piles of new weapons. Upgrade your gear, grab the event goodies and give every boss the day he deserves.'),
    @('GAME HIVE CORPORATION', '12/2013','UNITY (2017.4 BUILD)',
      'Coming soon to the collection. The beating goes on with new bosses, new places and a whole new arsenal of weapons and gadgets.'),
    @('GAME HIVE CORPORATION', '12/2015','UNITY 6 (CURRENT BUILD)',
      'Coming soon to the collection. Explore a whole world of places, gather your weapons and meet new bosses and friends along the way.')
)
for ($i = 0; $i -lt 4; $i++) {
    New-TextBlock "info$($i+1)" @("MADE BY:  $($info[$i][0])", "RELEASED:  $($info[$i][1])", "ENGINE:  $($info[$i][2])") 17 420 '6B3410' 'Bold' 0
    New-TextBlock "desc$($i+1)" @($info[$i][3]) 17 420 '3A2008' 'Regular' 0
}
# Crazy facts: the launcher cycles the description and these cards (fact<game>_<k>.png under fact_hdr.png).
# Counts, prices and times come from each game's own data tables (Resources\documents\WeaponInfo / StageInfo /
# BossInfo / RankInfo / SkinInfo / StoreInfo); "Kick the Boss" is the title of BTB1's own trailer; the 50 million
# downloads is Game Hive's figure from the BTB2 App Store page; Tap Titans is Game Hive's other big series.
$facts = @(
    @('The shop has 101 weapons, from a thumbtack to an air strike. One of them is just a fart.',
      'Among the weapons: an Annoying Wife, Santa Claus, Evil Sato-san and a Gangnam Dancer.',
      'Throwing money costs money: the Coins weapon unlocks for 9,999 coins, the most expensive unlock in the shop.',
      'Its first trailer had a different name for the game: Kick the Boss.',
      'It was translated into Chinese, Japanese, Korean, Spanish, French, German and Swedish.'),
    @('146 weapons, 11 bosses and 13 places to wreck, from a high school to a spaceship and a candy shop.',
      'Some weapons are built in real time: the Blunderbuss and the Flamethrower each take two whole days to put together.',
      'The most expensive weapon is the I.C.B.M., an intercontinental ballistic missile, for 12,500 coins.',
      'Reach level 60 and your rank is The Final Boss. That takes about 1,589 boss kills.',
      'The boss speaks 15 languages, including Russian, Turkish, Danish and Norwegian.'),
    @('The boss goes on a world tour: Tibet, the Australian ocean, a Russian winter, the Roman Colosseum and a Japanese temple.',
      '114 weapons, 65 boss skins and a secret stage.',
      'Weapons include a Dancing Cactus, Crabs, a Squeaky Hammer and a Cup of Joe.',
      'There are 100 ranks. The last one is Big Boss.'),
    @('The version in this collection runs on Unity 6, an engine that came out almost nine years after the game.',
      'Game Hive says the Beat the Boss series has passed 50 million downloads.',
      'Game Hive, the studio behind Beat the Boss, also made the hit tap game Tap Titans.')
)
New-TextBlock 'fact_hdr' @('FACT') 17 420 'C2410C' 'Bold' 0
for ($i = 0; $i -lt 4; $i++) {
    for ($k = 0; $k -lt $facts[$i].Count; $k++) { New-TextBlock "fact$($i+1)_$($k+1)" @($facts[$i][$k]) 17 420 '3A2008' 'Regular' 0 }
}
# Screenshots: shotN_K.png, 16:9. BTB1/BTB2 from the ports (btb\art\btbN_shotK.png, tools\make-shots.ps1),
# BTB3/BTB4 from the user's screenshots and covers.
$shots = @{ 1 = @('btb1_shot1.png', 'btb1_shot2.png', 'btb1_cover.png'); 2 = @('btb2_shot1.png', 'btb2_shot2.png', 'btb2_cover.png');
            3 = @('btb3_shot1.png', 'btb3_cover.png'); 4 = @('btb4_shot1.png', 'btb4_cover.png') }
foreach ($gi in 1..4) {
    $k = 0
    foreach ($f in $shots[$gi]) {
        $p = Join-Path $BTB "art\$f"
        if (-not (Test-Path -LiteralPath $p)) { continue }
        $k++
        $img = [Drawing.Image]::FromFile($p)
        $bmp = New-Object Drawing.Bitmap 832, 468
        $g = [Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
        $s = [Math]::Max(832.0 / $img.Width, 468.0 / $img.Height); $cw = [int](832 / $s); $ch = [int](468 / $s)
        $g.DrawImage($img, (New-Object Drawing.Rectangle 0, 0, 832, 468), (New-Object Drawing.Rectangle ([int](($img.Width - $cw) / 2)), ([int](($img.Height - $ch) / 2)), $cw, $ch), [Drawing.GraphicsUnit]::Pixel)
        $g.Dispose(); $img.Dispose()
        $bmp.Save((Join-Path $Out "shot$($gi)_$k.png"), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    }
}

# Gear: BTB2's own settings button (HUDCollection sprite hudMenuOptionButton, cut from atlas0_16.png and
# turned upright: the atlas stores it rotated). User request: "the same one used in beat the boss 2".
Copy-Art (Join-Path $BTB 'art\btb2_gear.png') 'gear.png'

# ---- Settings / Special Events panels in BTB2's Objectives panel style (user request 2026-12-16: "make the
# settings menus more style like the beat the boss 2 UI"). Built from BTB2's own pieces: the ObjectivePanel
# frame sprites (HUDCollection2 = atlas0_1.png, tinted with the prefab's sprite colour), objectivePanelBar row
# plates, objectiveCloseButton, and its EZ GUI bitmap fonts (Myriad title / rows, Calibri values).
. (Join-Path $PSScriptRoot 'bmfont.ps1')
$Atlas2 = [Drawing.Bitmap]::FromFile((Join-Path $BTB 'work\btb2\export\ExportedProject\Assets\Texture2D\atlas0_1.png'))
$FontDir = Join-Path $BTB 'work\btb2\export\ExportedProject\Assets\Resources\font\full'
$Myriad = Join-Path $FontDir 'FontMyriadWhite.txt'
$Calibri = Join-Path $FontDir 'FontCalibriWhite.txt'
# tk2d UVs (u0, u1, v0, v1; v from the bottom) -> atlas pixel rectangle; flipped sprites are stored turned 90 deg.
function Get-AtlasPiece([double]$u0, [double]$u1, [double]$v0, [double]$v1, [int]$turn = 0, [string]$atlas = '') {
    $A = $Atlas2
    if ($atlas -ne '') { $A = [Drawing.Bitmap]::FromFile((Join-Path $BTB "work\btb2\export\ExportedProject\Assets\Texture2D\$atlas")) }
    $x0 = [int][Math]::Round($u0 * $A.Width); $x1 = [int][Math]::Round($u1 * $A.Width)
    $y0 = [int][Math]::Round((1 - $v1) * $A.Height); $y1 = [int][Math]::Round((1 - $v0) * $A.Height)
    $c = $A.Clone((New-Object Drawing.Rectangle $x0, $y0, ($x1 - $x0), ($y1 - $y0)), $A.PixelFormat)
    if ($turn -eq 1) { $c.RotateFlip('Rotate270FlipNone') }
    return $c
}
function New-TintAttr([double]$r, [double]$g, [double]$b) {
    $cm = New-Object Drawing.Imaging.ColorMatrix
    $cm.Matrix00 = $r; $cm.Matrix11 = $g; $cm.Matrix22 = $b; $cm.Matrix33 = 1; $cm.Matrix44 = 1
    $ia = New-Object Drawing.Imaging.ImageAttributes; $ia.SetColorMatrix($cm); $ia.SetWrapMode('TileFlipXY'); return $ia
}
function Draw-Piece($g, $img, [int]$sx, [int]$sy, [int]$sw, [int]$sh, [double]$dx, [double]$dy, [double]$dw, [double]$dh, $ia) {
    $g.DrawImage($img, (New-Object Drawing.Rectangle ([int]$dx), ([int]$dy), ([int][Math]::Ceiling($dw)), ([int][Math]::Ceiling($dh))), $sx, $sy, $sw, $sh, [Drawing.GraphicsUnit]::Pixel, $ia)
}
# 9-slice of a whole piece (border b px of the source, drawn k times bigger) into the rectangle.
function Draw-Sliced($g, $img, [int]$b, [double]$k, [double]$x, [double]$y, [double]$w, [double]$h, $ia) {
    $iw = $img.Width; $ih = $img.Height; $d = $b * $k
    $cols = @(@(0, $b, $x, $d), @($b, ($iw - 2 * $b), $x, ($w - 2 * $d)), @(($iw - $b), $b, ($x + $w - $d), $d))
    $cols[1][2] = $x + $d
    $rows = @(@(0, $b, $y, $d), @($b, ($ih - 2 * $b), ($y + $d), ($h - 2 * $d)), @(($ih - $b), $b, ($y + $h - $d), $d))
    foreach ($c in $cols) { foreach ($r in $rows) { Draw-Piece $g $img $c[0] $r[0] $c[1] $r[1] $c[2] $r[2] $c[3] $r[3] $ia } }
}
$FrameTint = New-TintAttr 0.8094566 1 0.20457844
$NoTint = New-TintAttr 1 1 1
$pTop = Get-AtlasPiece 0.0020 0.8818 0.0020 0.1211
$pBottom = Get-AtlasPiece 0.8857 0.9336 0.0020 0.8818 1
$pLeft = Get-AtlasPiece 0.9375 0.9697 0.0020 0.4824
$pRight = Get-AtlasPiece 0.9375 0.9697 0.4863 0.9668
$pCenter = Get-AtlasPiece 0.9736 0.9814 0.0020 0.5488
# BTB2's weapon list panel (hudMenuBGBottom / LeftSide / RightSide from HUDCollection = atlas0_16.png,
# hudMenuBGCenter from HUDCollection2 = atlas0_1.png, flipped = stored turned).
$wBottom = Get-AtlasPiece 0.00195 0.42871 0.86524 0.92480 0 'atlas0_16.png'
$wLeft = Get-AtlasPiece 0.97266 0.99609 0.00195 0.42969 0 'atlas0_16.png'
$wRight = Get-AtlasPiece 0.97266 0.99512 0.43359 0.86133 0 'atlas0_16.png'
$wCenter = Get-AtlasPiece 0.25586 0.37012 0.12500 0.52148 1
$pBar = Get-AtlasPiece 0.0019541 0.1210928 0.8759775 0.9716787
$pClose = Get-AtlasPiece 0.1396 0.2119 0.8252 0.9082

# A BTB2 panel: w x h canvas (+10 shadow margin each side, like New-Panel), drawn at 2x. Frame pieces 1.5x.
# With -NoHeader the top edge is the bottom piece flipped (the info panel: the header's icon circle would sit
# under the game logo).
function New-Btb2Panel($name, [int]$w, [int]$h, [switch]$NoHeader, [switch]$Wood) {
$k = 1.5 * $HiRes
# -Wood: BTB2's weapon list panel instead (user request 2026-12-17, screenshot of the weapon list): the hudMenuBG
# frame pieces (HUDCollection = atlas0_16.png, untinted wood) around hudMenuBGCenter (HUDCollection2, stored
# turned, so the plank grain runs up and down as in the game).
$pTop = $script:pTop; $pBottom = $script:pBottom; $pLeft = $script:pLeft; $pRight = $script:pRight; $pCenter = $script:pCenter
$FrameTint = $script:FrameTint
if ($Wood) {
    $pBottom = $script:wBottom; $pLeft = $script:wLeft; $pRight = $script:wRight; $pCenter = $script:wCenter
    $FrameTint = $NoTint; $NoHeader = $true
}
$m = 10 * $HiRes; $PW = $w * $HiRes; $PH = $h * $HiRes
$bmp = New-Object Drawing.Bitmap ($PW + 2 * $m), ($PH + 2 * $m), ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [Drawing.Graphics]::FromImage($bmp); $g.Clear([Drawing.Color]::Transparent)
$g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.SmoothingMode = 'AntiAlias'
for ($i = 6; $i -ge 1; $i--) {
    $sb = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(16, 0, 0, 0))
    $g.FillRectangle($sb, ($m - $i * 2 + 4), ($m - $i * 2 + 14), ($PW + $i * 4 - 8), ($PH + $i * 4 - 8))
}
$topH = $pTop.Height * $k / 2; $botH = $pBottom.Height * $k / 2; $sideW = $pLeft.Width * $k / 2
if ($NoHeader) { $topH = $botH }
# Yellow body under the frame. It starts halfway up the header piece so the header's see-through lower edge
# has no gap to the background behind it (the frame is drawn over it).
if ($Wood) {
    # The planks are tiled at the frame's scale, not stretched.
    $tb = New-Object Drawing.TextureBrush $pCenter, ([Drawing.Drawing2D.WrapMode]::TileFlipXY)
    $tb.ScaleTransform($k / 2, $k / 2); $tb.TranslateTransform($m, $m, 'Append')
    $g.FillRectangle($tb, [float]($m + $sideW * 0.5), [float]($m + $topH * 0.5), [float]($PW - $sideW), [float]($PH - $topH * 0.5 - $botH * 0.4))
    $tb.Dispose(); $bt = 70
} else {
Draw-Piece $g $pCenter 0 0 $pCenter.Width $pCenter.Height ($m + $sideW * 0.5) ($m + $topH * 0.5) ($PW - $sideW) ($PH - $topH * 0.5 - $botH * 0.4) $NoTint
}
# Top (icon circle kept round: left 170 px and right 40 px unstretched), bottom, sides.
$lt = 170; $rt = 40
if (-not $Wood) { $bt = 40 }
if ($NoHeader) {
    $pT = $pBottom.Clone(); $pT.RotateFlip('RotateNoneFlipY')
    Draw-Piece $g $pT 0 0 $bt $pT.Height $m $m ($bt * $k / 2) $topH $FrameTint
    Draw-Piece $g $pT $bt 0 ($pT.Width - 2 * $bt) $pT.Height ($m + $bt * $k / 2 - 1) $m ($PW - $bt * $k + 2) $topH $FrameTint
    Draw-Piece $g $pT ($pT.Width - $bt) 0 $bt $pT.Height ($m + $PW - $bt * $k / 2) $m ($bt * $k / 2) $topH $FrameTint
    $pT.Dispose()
} else {
Draw-Piece $g $pTop 0 0 $lt $pTop.Height $m $m ($lt * $k / 2) ($pTop.Height * $k / 2) $FrameTint
Draw-Piece $g $pTop $lt 0 ($pTop.Width - $lt - $rt) $pTop.Height ($m + $lt * $k / 2 - 1) $m ($PW - ($lt + $rt) * $k / 2 + 2) ($pTop.Height * $k / 2) $FrameTint
Draw-Piece $g $pTop ($pTop.Width - $rt) 0 $rt $pTop.Height ($m + $PW - $rt * $k / 2) $m ($rt * $k / 2) ($pTop.Height * $k / 2) $FrameTint
}
Draw-Piece $g $pBottom 0 0 $bt $pBottom.Height $m ($m + $PH - $botH) ($bt * $k / 2) $botH $FrameTint
Draw-Piece $g $pBottom $bt 0 ($pBottom.Width - 2 * $bt) $pBottom.Height ($m + $bt * $k / 2 - 1) ($m + $PH - $botH) ($PW - $bt * $k + 2) $botH $FrameTint
Draw-Piece $g $pBottom ($pBottom.Width - $bt) 0 $bt $pBottom.Height ($m + $PW - $bt * $k / 2) ($m + $PH - $botH) ($bt * $k / 2) $botH $FrameTint
$sy0 = $m + $topH - 2; $sh = $PH - $topH - $botH + 4
Draw-Piece $g $pLeft 0 20 $pLeft.Width ($pLeft.Height - 40) $m $sy0 $sideW $sh $FrameTint
Draw-Piece $g $pRight 0 20 $pRight.Width ($pRight.Height - 40) ($m + $PW - $sideW) $sy0 $sideW $sh $FrameTint
$g.Dispose(); $bmp.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
"${name}: top $([int]($topH / $HiRes)) bottom $([int]($botH / $HiRes)) side $([int]($sideW / $HiRes)) canvas px"
}
# Controller cursor (collection/pad.rs, user: "make the cursor one of the boss hands"): Joe's hand from BTB1
# (the two-tone mitten, light pink FCCEBF / peach F0884F, navy suit cuff 0E1838 / 1E3A7A, colours sampled from
# art\btb1_shot1.png), pointing up-left like a mouse pointer. 56x56 drawn at 2x; the tip is at (8, 8).
# pad_cursor_down is the pressed look (A held): squashed a little and darker.
foreach ($v in @(@('pad_cursor', 1.0, 1.0), @('pad_cursor_down', 0.9, 0.86))) {
    $s = 56 * $HiRes; $bmp = New-Object Drawing.Bitmap $s, $s, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.Clear([Drawing.Color]::Transparent)
    $H = $HiRes; $sc = $v[1]; $dk = $v[2]
    function Get-Col([int]$r, [int]$gg, [int]$b) { [Drawing.Color]::FromArgb(255, [int]($r * $dk), [int]($gg * $dk), [int]($b * $dk)) }
    # Everything is drawn along the pointing axis, then turned 45 deg so the tip points up-left.
    $g.TranslateTransform(8 * $H, 8 * $H); $g.RotateTransform(45); $g.ScaleTransform($sc, $sc)
    $len = 58 * $H; $wid = 28 * $H
    # Drop shadow.
    $g.FillEllipse((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(80, 0, 0, 0))), (3 * $H), (-$wid / 2 + 5 * $H), ($len * 0.62), $wid)
    $g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(80, 0, 0, 0))), ($len * 0.55 + 3 * $H), (-$wid * 0.42 + 5 * $H), ($len * 0.3), ($wid * 0.84))
    # Cuff (navy sleeve) behind the hand.
    $cuff = New-Object Drawing.RectangleF ($len * 0.52), (-$wid * 0.44), ($len * 0.32), ($wid * 0.88)
    $cb = New-Object Drawing.Drawing2D.LinearGradientBrush $cuff, (Get-Col 30 58 122), (Get-Col 14 24 56), ([Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $g.FillRectangle($cb, $cuff)
    $g.DrawRectangle((New-Object Drawing.Pen ((Get-Col 8 12 30)), (1.5 * $H)), $cuff.X, $cuff.Y, $cuff.Width, $cuff.Height)
    # The mitten: an egg, light pink on the top half, peach below, with a soft band between (the boss's shading).
    $hand = New-Object Drawing.RectangleF 0, (-$wid / 2), ($len * 0.62), $wid
    $hb = New-Object Drawing.Drawing2D.LinearGradientBrush $hand, (Get-Col 252 206 191), (Get-Col 240 136 79), ([Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $bl = New-Object Drawing.Drawing2D.Blend 4
    $bl.Factors = [single[]]@(0, 0.15, 0.85, 1); $bl.Positions = [single[]]@(0, 0.45, 0.62, 1); $hb.Blend = $bl
    $g.FillEllipse($hb, $hand)
    $g.FillEllipse((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(150, 255, 236, 228))), ($len * 0.08), (-$wid * 0.36), ($len * 0.3), ($wid * 0.22))
    $g.DrawEllipse((New-Object Drawing.Pen ((Get-Col 150 70 40)), (1.5 * $H)), $hand)
    $g.Dispose(); $bmp.Save((Join-Path $Out "$($v[0]).png"), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
New-Btb2Panel 'set_panel' 820 560
New-Btb2Panel 'info_panel' 470 610 -Wood

# Row plates (objectivePanelBar, 9-sliced like the ObjectiveMenuItem background): settings rows and event chips.
function New-Plate($name, [int]$w, [int]$h, [int]$border = 28) {
    $bw = $w * $HiRes; $bh = $h * $HiRes
    $b = New-Object Drawing.Bitmap $bw, $bh, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $gg = [Drawing.Graphics]::FromImage($b); $gg.Clear([Drawing.Color]::Transparent); $gg.InterpolationMode = 'HighQualityBicubic'; $gg.PixelOffsetMode = 'HighQuality'
    $kk = [Math]::Min(1.0 * $HiRes * 0.75, $bh / (2.0 * $border))
    Draw-Sliced $gg $pBar $border $kk 0 0 $bw $bh $NoTint
    $gg.Dispose(); $b.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
}
New-Plate 'set_row' 700 76
New-Plate 'set_row_big' 700 112
New-Plate 'set_row_small' 700 58
New-Plate 'set_chip' 262 46 24
# Close: the gear with the X (objectiveCloseButton), 1.5x.
$cb = New-Object Drawing.Bitmap ([int]($pClose.Width * $k)), ([int]($pClose.Height * $k)), ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gg = [Drawing.Graphics]::FromImage($cb); $gg.InterpolationMode = 'HighQualityBicubic'; $gg.PixelOffsetMode = 'HighQuality'
$gg.DrawImage($pClose, 0, 0, $cb.Width, $cb.Height); $gg.Dispose(); $cb.Save((Join-Path $Out 'set_close.png'), [Drawing.Imaging.ImageFormat]::Png); $cb.Dispose()
# Header icons in the frame's round slot: the settings gear, and BTB2's objectives target (tinted like the panel's).
$ib = [Drawing.Bitmap]::FromFile((Join-Path $BTB 'art\btb2_gear.png'))
$ib.Save((Join-Path $Out 'set_icon_settings.png'), [Drawing.Imaging.ImageFormat]::Png); $ib.Dispose()
$Atlas1 = [Drawing.Bitmap]::FromFile((Join-Path $BTB 'work\btb2\export\ExportedProject\Assets\Texture2D\atlas0_16.png'))
$x0 = [int](0.3271 * $Atlas1.Width); $x1 = [int](0.3994 * $Atlas1.Width); $y0 = [int]((1 - 0.6475) * $Atlas1.Height); $y1 = [int]((1 - 0.5752) * $Atlas1.Height)
$tgt = $Atlas1.Clone((New-Object Drawing.Rectangle $x0, $y0, ($x1 - $x0), ($y1 - $y0)), $Atlas1.PixelFormat); $Atlas1.Dispose()
$tb = New-Object Drawing.Bitmap $tgt.Width, $tgt.Height, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gg = [Drawing.Graphics]::FromImage($tb); Draw-Piece $gg $tgt 0 0 $tgt.Width $tgt.Height 0 0 $tgt.Width $tgt.Height (New-TintAttr 0.7529133 1 0.20429292); $gg.Dispose()
$tb.Save((Join-Path $Out 'set_icon_events.png'), [Drawing.Imaging.ImageFormat]::Png); $tb.Dispose(); $tgt.Dispose()
$Atlas2.Dispose()

# Text in BTB2's fonts (2x). Colours from the prefabs: ObjectiveMenuItem Description green, reward label blue / red.
$Navy = '22385A'; $Green = '85B632'; $Blue = '55A6C4'; $Red = 'A9002B'; $Coin = 'E39B1F'
function Out-Text($name, $font, $text, [float]$size, $tint, [switch]$Shadow) { New-BmText -Font $font -Text $text -Out (Join-Path $Out "$name.png") -Scale ($size * $HiRes) -Tint $tint -Shadow:$Shadow }
Out-Text 'set_title_settings' $Myriad 'Settings' 1.35 'FFFFFF' -Shadow
Out-Text 'set_title_events' $Myriad 'Special Events' 1.35 'FFFFFF' -Shadow
$rowsText = @(
    @('fps', 'FPS Limit', 'How fast the games are allowed to run'),
    @('counter', 'FPS Counter', 'Shows the frame rate in the corner (F key)'),
    @('full', 'Fullscreen', 'Fill the whole screen (F11 or Alt+Enter)'),
    @('vol', 'Volume', 'Sound and music for every game'),
    @('events', 'Special Events', 'Turn each game''s special events on or off'),
    @('overrides', 'Game Overrides', 'Change how each game behaves'),
    @('cheats', 'Cheats', 'Coins, diamonds and unlocks for each game'),
    @('controls', 'Controls', 'Keyboard, mouse and controller buttons'),
    @('credits', 'Credits', 'Who made the games and this collection')
)
Out-Text 'set_title_controls' $Myriad 'Controls' 1.35 'FFFFFF' -Shadow
# The Controls panel's two columns (collection/pad.rs, engine/input.rs, host/pc/main_pc.c).
New-TextBlock 'controls_pc' @('KEYBOARD AND MOUSE', '',
    'Left click:  touch / tap', 'Hold and drag:  grab weapons and the boss', 'Right click:  long press',
    'Mouse wheel:  scroll the weapon list', 'Esc:  back', 'F:  FPS counter', 'F11 or Alt+Enter:  fullscreen') 15 360 $Navy 'Bold' 0
New-TextBlock 'controls_pad' @('CONTROLLER', '',
    'Left stick:  move the boss hand', 'Right stick:  move it fast (shake!)', 'A (hold):  touch, grab and drag',
    'B:  back', 'X:  open / close the menu', 'Y:  shop', 'LB / RB:  previous / next category',
    'LT / RT:  scroll the weapon list', 'Start:  quit to the launcher', '',
    'Launcher:  stick or D-pad to move,', 'A to pick, B to go back') 15 360 $Navy 'Bold' 0
Out-Text 'set_title_overrides' $Myriad 'Game Overrides' 1.35 'FFFFFF' -Shadow
Out-Text 'set_title_cheats' $Myriad 'Cheats' 1.35 'FFFFFF' -Shadow
Out-Text 'set_title_credits' $Myriad 'Credits' 1.35 'FFFFFF' -Shadow
Out-Text 'set_sub_soon' $Myriad 'Coming soon' 0.9 $Red
$credits = @(
    @('Beat the Boss Collection', 0.95, $Navy),
    @('Ported by Charliebear31', 0.8, $Coin),
    @('Beat the Boss 1, 2, 3 and 4 by Game Hive Corporation', 0.56, $Navy),
    @('The games, their art, music and sound belong to Game Hive', 0.5, $Green),
    @('Beta tested by DarkTemple32', 0.62, $Coin)
)
# Game Overrides / Cheats switches (collection/options.rs OVERRIDES, CHEATS): opt_<key>_<on|off>.
$opts = @(@('btb1.objects', 'No Object Limit'), @('btb2.objects', 'No Object Limit'), @('btb2.drops', 'No Drop Limit'),
    @('btb1.coins', 'Infinite Coins'), @('btb1.diamonds', 'Infinite Diamonds'), @('btb2.coins', 'Infinite Coins'), @('btb2.diamonds', 'Infinite Diamonds'))
foreach ($o in $opts) { foreach ($md in @(@('on', 'On', '4E9A1E'), @('off', 'Off', $Red))) { Out-Text "opt_$($o[0])_$($md[0])" $Myriad "$($o[1]): $($md[1])" 0.56 $md[2] } }
Out-Text 'set_opt_hint' $Myriad 'Changes take effect the next time the game starts' 0.48 $Green
for ($i = 0; $i -lt $credits.Count; $i++) { Out-Text "credits_$($i + 1)" $Myriad $credits[$i][0] $credits[$i][1] $credits[$i][2] }
foreach ($r in $rowsText) { Out-Text "set_t_$($r[0])" $Myriad $r[1] 0.78 $Navy; Out-Text "set_d_$($r[0])" $Myriad $r[2] 0.5 $Green }
$vals = @(
    @('fps', @(@('0', 'Unlocked', $Green), @('30', '30', $Blue), @('60', '60', $Blue), @('120', '120', $Blue), @('144', '144', $Blue))),
    @('counter', @(@('on', 'On', $Green), @('off', 'Off', $Red))),
    @('full', @(@('on', 'On', $Green), @('off', 'Off', $Red))),
    @('vol', @(@('100', '100%', $Green), @('75', '75%', $Blue), @('50', '50%', $Blue), @('25', '25%', $Blue), @('0', 'Muted', $Red)))
)
foreach ($v in $vals) { foreach ($e in $v[1]) { Out-Text "setv_$($v[0])_$($e[0])" $Calibri $e[1] 0.95 $e[2] } }
Out-Text 'setv_events' $Calibri 'Open  >' 0.95 $Coin
for ($i = 1; $i -le 4; $i++) { Out-Text "set_g$i" $Myriad "Beat the Boss $i" 0.72 $Navy }
Out-Text 'set_soon' $Myriad 'Coming soon' 0.62 $Red
Out-Text 'set_ev_hint' $Myriad 'Auto = by the real date     On = always     Off = never' 0.48 $Green
foreach ($e in $events) {
    $nm = (Get-Culture).TextInfo.ToTitleCase($e[1].ToLower())
    foreach ($md in @(@('auto', 'Auto', $Navy), @('on', 'On', '4E9A1E'), @('off', 'Off', $Red))) { Out-Text "evs_$($e[0])_$($md[0])" $Myriad "$($nm): $($md[1])" 0.56 $md[2] }
}
Get-ChildItem -LiteralPath $Out | Measure-Object | ForEach-Object { "launcher art: $($_.Count) files in $Out" }
