# THE OIL CAN'S PRINT (docs/SPECIES.md): OIL in cream letters with a drop of oil over it, on nothing, so the can's red shows round it.
#   powershell -ExecutionPolicy Bypass -File oil_label.ps1
# Writes CityX/Assets/CityX/Weapons/Cans/OilCanLabel.png. Printed half way round the can, as tall as it is wide (PhizzCanBuilder).
Add-Type -AssemblyName System.Drawing
$out = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "..\..\Assets\CityX\Weapons\Cans\OilCanLabel.png"
$size = 512
$picture = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($picture)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)
$cream = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 244, 232, 204))
$dark = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 24, 18, 16))

# A cream disc with the drop in it, and the word under it.
$g.FillEllipse($cream, 176, 70, 160, 160)
$drop = New-Object System.Drawing.Drawing2D.GraphicsPath
$drop.AddBezier(256, 88, 262, 122, 298, 146, 298, 174)
$drop.AddBezier(298, 174, 298, 198, 279, 214, 256, 214)
$drop.AddBezier(256, 214, 233, 214, 214, 198, 214, 174)
$drop.AddBezier(214, 174, 214, 146, 250, 122, 256, 88)
$g.FillPath($dark, $drop)

$word = New-Object System.Drawing.Drawing2D.GraphicsPath
$word.AddString("OIL", (New-Object System.Drawing.FontFamily "Impact"), 0, 200.0, (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)
$b = $word.GetBounds()
$fit = New-Object System.Drawing.Drawing2D.Matrix
$fit.Translate(256 - ($b.X + $b.Width / 2), 258 - $b.Y)
$word.Transform($fit)
$g.FillPath($cream, $word)
$g.Dispose()
$picture.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
