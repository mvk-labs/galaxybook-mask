# Generates a crisp multi-resolution Windows .ico (16, 32, 48, 64, 256) for GalaxyBookMask
Add-Type -AssemblyName System.Drawing

$outPath = Join-Path $PSScriptRoot "app.ico"
$sizes = @(16, 32, 48, 64, 256)
$pngStreams = @()

foreach ($sz in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [Math]::Max(1, [int]($sz * 0.06))
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($sz - 2 * $pad), ($sz - 2 * $pad))
    $radius = [float]($sz * 0.24)

    # Rounded square path
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    # Gradient background (deep Galaxy indigo to vibrant Samsung blue)
    $c1 = [System.Drawing.Color]::FromArgb(255, 22, 44, 110)
    $c2 = [System.Drawing.Color]::FromArgb(255, 62, 130, 246)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $c1, $c2, 45)
    $g.FillPath($brush, $path)

    # Subtle inner border
    $penWidth = [Math]::Max(1, [float]($sz * 0.025))
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(90, 255, 255, 255), $penWidth)
    $g.DrawPath($borderPen, $path)

    # Draw stylized Galaxy/Laptop + Sparkle glyph in white
    $cx = $sz / 2.0
    $cy = $sz / 2.0

    # Stylized shield/laptop screen outline
    $w = $sz * 0.48
    $h = $sz * 0.34
    $sx = $cx - $w / 2.0
    $sy = $cy - $h / 2.0 - $sz * 0.04
    $sr = [Math]::Max(1.5, $sz * 0.05)

    $screenPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $sd = $sr * 2
    $screenPath.AddArc($sx, $sy, $sd, $sd, 180, 90)
    $screenPath.AddArc($sx + $w - $sd, $sy, $sd, $sd, 270, 90)
    $screenPath.AddArc($sx + $w - $sd, $sy + $h - $sd, $sd, $sd, 0, 90)
    $screenPath.AddArc($sx, $sy + $h - $sd, $sd, $sd, 90, 90)
    $screenPath.CloseFigure()

    $whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(235, 255, 255, 255))
    $stroke = [Math]::Max(1.2, [float]($sz * 0.065))
    $whitePen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, $stroke)
    $whitePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $whitePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $g.DrawPath($whitePen, $screenPath)

    # Laptop base line
    $baseY = $sy + $h + $sz * 0.09
    $baseW = $sz * 0.62
    $g.DrawLine($whitePen, [float]($cx - $baseW / 2.0), [float]$baseY, [float]($cx + $baseW / 2.0), [float]$baseY)

    # Small Galaxy 4-point star inside screen
    $starR = $sz * 0.11
    $starCy = $sy + $h / 2.0
    $starPts = @(
        (New-Object System.Drawing.PointF($cx, ($starCy - $starR))),
        (New-Object System.Drawing.PointF(($cx + $starR * 0.28), ($starCy - $starR * 0.28))),
        (New-Object System.Drawing.PointF(($cx + $starR), $starCy)),
        (New-Object System.Drawing.PointF(($cx + $starR * 0.28), ($starCy + $starR * 0.28))),
        (New-Object System.Drawing.PointF($cx, ($starCy + $starR))),
        (New-Object System.Drawing.PointF(($cx - $starR * 0.28), ($starCy + $starR * 0.28))),
        (New-Object System.Drawing.PointF(($cx - $starR), $starCy)),
        (New-Object System.Drawing.PointF(($cx - $starR * 0.28), ($starCy - $starR * 0.28)))
    )
    $g.FillPolygon($whiteBrush, $starPts)

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngStreams += ,($ms.ToArray(), $sz)

    $whitePen.Dispose()
    $whiteBrush.Dispose()
    $screenPath.Dispose()
    $borderPen.Dispose()
    $brush.Dispose()
    $path.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

# Write ICO container (Vista+ PNG-in-ICO format)
$fs = [System.IO.File]::Open($outPath, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)

# ICONDIR: reserved(2)=0, type(2)=1, count(2)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$pngStreams.Count)

$offset = 6 + (16 * $pngStreams.Count)
foreach ($item in $pngStreams) {
    $bytes = $item[0]
    $sz = $item[1]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim)              # width
    $bw.Write($dim)              # height
    $bw.Write([byte]0)           # color count
    $bw.Write([byte]0)           # reserved
    $bw.Write([uint16]1)         # planes
    $bw.Write([uint16]32)        # bpp
    $bw.Write([uint32]$bytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}

foreach ($item in $pngStreams) {
    $bw.Write($item[0])
}

$bw.Close()
$fs.Close()
Write-Output "Generated icon: $outPath"
