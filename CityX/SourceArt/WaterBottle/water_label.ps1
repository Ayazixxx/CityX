# THE WATER BOTTLE'S LABEL (docs/PHIZZ_CAN.md "The water bottle"): pale blue, a round blue picture with WATER in it. Our own label, laid out as the
# one in the owner's picture is; that one is another company's and is not copied.
#   powershell -ExecutionPolicy Bypass -File water_label.ps1 [-Out file.png]
# Writes CityX/Assets/CityX/Weapons/Cans/WaterLabel.png. It goes half way round the bottle, and round again behind (WaterBottleBuilder).
param([string]$Out)
Add-Type -AssemblyName System.Drawing
if (-not $Out) { $Out = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "..\..\Assets\CityX\Weapons\Cans\WaterLabel.png" }
# Drawn as wide as it is on the bottle and squeezed into the picture's width.
$high = 512.0
$wide = 1254.0
$picture = New-Object System.Drawing.Bitmap 1024, 512, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($picture)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$g.ScaleTransform(1024.0 / $wide, 1.0)

function Colour($r, $gr, $b) { [System.Drawing.Color]::FromArgb(255, $r, $gr, $b) }
function Brush($r, $gr, $b) { New-Object System.Drawing.SolidBrush (Colour $r $gr $b) }
function Word($text, $family, $style, $height, $middleX, $middleY, $brush) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddString($text, (New-Object System.Drawing.FontFamily $family), $style, 200.0, (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)
    $b = $path.GetBounds()
    $times = $height / $b.Height
    $fit = New-Object System.Drawing.Drawing2D.Matrix
    $fit.Translate($middleX, $middleY)
    $fit.Scale($times, $times)
    $fit.Translate(-($b.X + $b.Width / 2), -($b.Y + $b.Height / 2))
    $path.Transform($fit)
    $g.FillPath($brush, $path)
}

# Pale in the middle, bluer toward each end, so the two halves meet in one colour.
$ground = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.RectangleF 0, 0, $wide, $high), (Colour 120 200 232), (Colour 120 200 232), 0.0
$blend = New-Object System.Drawing.Drawing2D.ColorBlend 4
$blend.Colors = @((Colour 120 200 232), (Colour 206 236 248), (Colour 206 236 248), (Colour 120 200 232))
$blend.Positions = @(0.0, 0.3, 0.7, 1.0)
$ground.InterpolationColors = $blend
$g.FillRectangle($ground, 0, 0, $wide, $high)

# The round picture: a teal rim, deep blue, a lighter swell of water across its foot.
$x = $wide / 2; $y = $high / 2
$g.FillEllipse((Brush 40 150 170), $x - 232, $y - 232, 464, 464)
$round = New-Object System.Drawing.Drawing2D.GraphicsPath
$round.AddEllipse($x - 216, $y - 216, 432, 432)
$g.FillPath((Brush 22 62 140), $round)
$g.SetClip($round)
$swell = New-Object System.Drawing.Drawing2D.GraphicsPath
$swell.AddBezier($x - 230, $y + 96, $x - 120, $y + 30, $x - 40, $y + 150, $x + 60, $y + 96)
$swell.AddBezier($x + 60, $y + 96, $x + 130, $y + 58, $x + 180, $y + 70, $x + 230, $y + 110)
$swell.AddLine($x + 230, $y + 240, $x - 230, $y + 240)
$g.FillPath((Brush 46 134 206), $swell)
$g.ResetClip()
$white = Brush 250 252 255
Word "WATER" "Arial Black" 0 70 $x ($y - 14) $white

$navy = Brush 24 48 120
Word "PURIFIED" "Arial" 1 34 210 96 $navy
Word "WATER" "Arial" 1 34 210 146 $navy
Word "33.8 FL OZ" "Arial" 1 30 210 390 $navy
Word "(1 L)" "Arial" 1 34 210 436 $navy

# A drop in a pink round, where the picture has its pink one.
$dx = 1040; $dy = 300
$g.FillEllipse((Brush 232 52 130), $dx - 92, $dy - 92, 184, 184)
$drop = New-Object System.Drawing.Drawing2D.GraphicsPath
$drop.AddBezier($dx, $dy - 70, $dx + 6, $dy - 34, $dx + 46, $dy - 8, $dx + 46, $dy + 20)
$drop.AddBezier($dx + 46, $dy + 20, $dx + 46, $dy + 46, $dx + 25, $dy + 64, $dx, $dy + 64)
$drop.AddBezier($dx, $dy + 64, $dx - 25, $dy + 64, $dx - 46, $dy + 46, $dx - 46, $dy + 20)
$drop.AddBezier($dx - 46, $dy + 20, $dx - 46, $dy - 8, $dx - 6, $dy - 34, $dx, $dy - 70)
$g.FillPath($white, $drop)
$g.Dispose()
$picture.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
