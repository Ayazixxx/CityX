# The "TASTE THE PHIZZ" advert (owner, 2026-12-04, from their reference picture: two cans in a splash on yellow, a pale banana behind
# brush lettering), in the game's own look: flat colours and black lines. The cans are the game's own (PhizzAdvertCapture renders them
# on a key colour); the rest is drawn here. Lettering: Permanent Marker (Apache licence), which has to be installed.
#
#   powershell -ExecutionPolicy Bypass -File CityX/SourceArt/Phizz/phizz_taste_advert.ps1
#
# Reads  CityX/Logs/CityShots/phizz-advert-cans.png
# Writes CityX/Assets/CityX/View/Resources/Adverts/PhizzTaste.png (1280 x 720)
param(
    [string]$Cans = (Join-Path $PSScriptRoot '..\..\Logs\CityShots\phizz-advert-cans.png'),
    [string]$Out = (Join-Path $PSScriptRoot '..\..\Assets\CityX\View\Resources\Adverts\PhizzTaste.png')
)
Add-Type -AssemblyName System.Drawing
$W = 1280; $H = 720
$bmp = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.InterpolationMode = 'HighQualityBicubic'
$g.TextRenderingHint = 'AntiAlias'
$rng = New-Object System.Random(7)
function Col([int]$r, [int]$gr, [int]$b) { [System.Drawing.Color]::FromArgb(255, $r, $gr, $b) }
$black = Col 14 14 16

# --- the ground: a warm yellow, lighter in the middle
$ellipse = New-Object System.Drawing.Drawing2D.GraphicsPath
$ellipse.AddEllipse(-420, -420, $W + 840, $H + 840)
$glow = New-Object System.Drawing.Drawing2D.PathGradientBrush($ellipse)
$glow.CenterPoint = New-Object System.Drawing.PointF(560, 330)
$glow.CenterColor = Col 255 205 40
$glow.SurroundColors = @((Col 226 150 0))
$g.FillRectangle((New-Object System.Drawing.SolidBrush((Col 226 150 0))), 0, 0, $W, $H)
$g.FillPath($glow, $ellipse)

# --- the banana, pale, behind the lettering
$banana = New-Object System.Drawing.Drawing2D.GraphicsPath
$banana.AddBezier(612, 628, 730, 580, 812, 370, 806, 122)
$banana.AddLine(806, 122, 796, 72)
$banana.AddLine(796, 72, 838, 64)
$banana.AddLine(838, 64, 852, 116)
$banana.AddBezier(852, 116, 1000, 430, 830, 716, 612, 628)
$banana.CloseFigure()
$g.FillPath((New-Object System.Drawing.SolidBrush((Col 255 222 96))), $banana)
$ridge = New-Object System.Drawing.Pen((Col 246 190 48), 5)
$g.DrawBezier($ridge, 660, 628, 800, 590, 900, 400, 832, 122)

# --- the splash behind the cans: two layers of liquid, black lines round each, and drops
function Splash([single]$cx, [single]$cy, [single]$inner, [single]$outer, [int]$spikes, $fill, [single]$squash) {
    $pts = New-Object 'System.Collections.Generic.List[System.Drawing.PointF]'
    for ($i = 0; $i -lt $spikes * 2; $i++) {
        $a = [Math]::PI * $i / $spikes + ($rng.NextDouble() - 0.5) * 0.18
        $r = if ($i % 2 -eq 0) { $outer * (0.72 + $rng.NextDouble() * 0.5) } else { $inner * (0.85 + $rng.NextDouble() * 0.3) }
        $pts.Add((New-Object System.Drawing.PointF(($cx + [Math]::Cos($a) * $r), ($cy + [Math]::Sin($a) * $r * $squash))))
    }
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddClosedCurve($pts.ToArray(), 0.55)
    $g.FillPath((New-Object System.Drawing.SolidBrush($fill)), $path)
    $pen = New-Object System.Drawing.Pen($black, 4); $pen.LineJoin = 'Round'
    $g.DrawPath($pen, $path)
}
Splash 318 392 215 372 13 (Col 222 142 0) 0.9
Splash 314 380 172 300 11 (Col 255 226 64) 0.93
for ($i = 0; $i -lt 34; $i++) {
    $a = $rng.NextDouble() * [Math]::PI * 2
    $r = 285 + $rng.NextDouble() * 150
    $x = 318 + [Math]::Cos($a) * $r; $y = 395 + [Math]::Sin($a) * $r * 0.9
    if ($x -gt 640 -or $x -lt 8 -or $y -lt 8 -or $y -gt $H - 8) { continue }
    $s = 7 + $rng.NextDouble() * 17
    $drop = if ($rng.NextDouble() -lt 0.5) { Col 255 226 64 } else { Col 222 142 0 }
    $g.FillEllipse((New-Object System.Drawing.SolidBrush($drop)), [single]($x - $s / 2), [single]($y - $s / 2), [single]$s, [single]($s * 1.15))
    $g.DrawEllipse((New-Object System.Drawing.Pen($black, 3)), [single]($x - $s / 2), [single]($y - $s / 2), [single]$s, [single]($s * 1.15))
}

# --- the cans, cut out of their key colour (their outline is black, so a part-covered edge is black at that cover)
$src = New-Object System.Drawing.Bitmap($Cans)
$cut = New-Object System.Drawing.Bitmap($src.Width, $src.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$rect = New-Object System.Drawing.Rectangle(0, 0, $src.Width, $src.Height)
$sd = $src.LockBits($rect, 'ReadOnly', [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$cd = $cut.LockBits($rect, 'WriteOnly', [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$bytes = New-Object byte[] ($sd.Stride * $src.Height)
[System.Runtime.InteropServices.Marshal]::Copy($sd.Scan0, $bytes, 0, $bytes.Length)
$x0 = $src.Width; $y0 = $src.Height; $x1 = 0; $y1 = 0
for ($y = 0; $y -lt $src.Height; $y++) {
    $row = $y * $sd.Stride
    for ($x = 0; $x -lt $src.Width; $x++) {
        $i = $row + $x * 4
        $b = $bytes[$i]; $gr = $bytes[$i + 1]; $r = $bytes[$i + 2]
        $key = [Math]::Min($r, $b) - $gr        # how much of the key colour is in it
        if ($key -gt 150) { $bytes[$i + 3] = 0; continue }
        if ($key -gt 40) {
            $bytes[$i] = 14; $bytes[$i + 1] = 14; $bytes[$i + 2] = 16
            $bytes[$i + 3] = [byte](255 - [Math]::Min(255, ($key - 40) * 255 / 110))
        } else { $bytes[$i + 3] = 255 }
        if ($x -lt $x0) { $x0 = $x }; if ($x -gt $x1) { $x1 = $x }; if ($y -lt $y0) { $y0 = $y }; if ($y -gt $y1) { $y1 = $y }
    }
}
[System.Runtime.InteropServices.Marshal]::Copy($bytes, 0, $cd.Scan0, $bytes.Length)
$src.UnlockBits($sd); $cut.UnlockBits($cd)
$cw = $x1 - $x0 + 1; $ch = $y1 - $y0 + 1
$scale = 520.0 / $ch
$g.DrawImage($cut, (New-Object System.Drawing.RectangleF(72, 104, [single]($cw * $scale), [single]($ch * $scale))),
    (New-Object System.Drawing.RectangleF($x0, $y0, $cw, $ch)), 'Pixel')

# --- the lettering: white, a black line round it, a little uphill
$family = New-Object System.Drawing.FontFamily('Permanent Marker')
function Word([string]$text, [single]$size, [single]$x, [single]$y, [single]$turn) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddString($text, $family, 0, $size, (New-Object System.Drawing.PointF(0, 0)), [System.Drawing.StringFormat]::GenericTypographic)
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate($x, $y); $m.Rotate($turn)
    $path.Transform($m)
    $shade = $path.Clone(); $down = New-Object System.Drawing.Drawing2D.Matrix; $down.Translate(7, 8); $shade.Transform($down)
    $g.FillPath((New-Object System.Drawing.SolidBrush((Col 196 120 0))), $shade)
    $pen = New-Object System.Drawing.Pen($black, 9); $pen.LineJoin = 'Round'
    $g.DrawPath($pen, $path)
    $g.FillPath([System.Drawing.Brushes]::White, $path)
}
Word 'TASTE' 150 722 118 -7
Word 'THE' 96 852 268 -7
Word 'PHIZZ' 160 726 380 -7

$dir = Split-Path $Out
if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force $dir | Out-Null }
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose(); $src.Dispose(); $cut.Dispose()
Write-Host "-> $Out"
