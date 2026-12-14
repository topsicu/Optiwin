$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$repoRoot = Split-Path -Parent $PSScriptRoot
$assetsDir = Join-Path $repoRoot "src\Optiwin.App\Assets"
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null
$icoPath = Join-Path $assetsDir "Optiwin.ico"

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconFrame {
    param([int]$size)

    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [Math]::Max(1.0, $size * 0.055)
    $boxSize = $size - ($pad * 2.0)
    $radius = $boxSize * 0.24
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, $boxSize, $boxSize)
    $squircle = New-RoundedRectPath -x $rect.X -y $rect.Y -w $rect.Width -h $rect.Height -r $radius

    # 1. Deep Obsidian Glass Base Gradient
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($rect.X, $rect.Y),
        [System.Drawing.PointF]::new($rect.Right, $rect.Bottom),
        [System.Drawing.Color]::FromArgb(255, 16, 22, 38),
        [System.Drawing.Color]::FromArgb(255, 7, 10, 18))
    $g.FillPath($bgBrush, $squircle)

    # 2. Subtle blue-cyan ambient glow inside the squircle
    $oldClip = $g.Clip
    $g.SetClip($squircle)
    $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glowPath.AddEllipse($rect.X - $boxSize * 0.1, $rect.Y - $boxSize * 0.15, $boxSize * 1.15, $boxSize * 0.95)
    $glowBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
    $glowBrush.CenterColor = [System.Drawing.Color]::FromArgb(72, 56, 189, 248)
    $glowBrush.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 56, 189, 248))
    $g.FillPath($glowBrush, $glowPath)

    # 3. Top caustic liquid-glass sheen
    $sheenRect = New-Object System.Drawing.RectangleF($rect.X, $rect.Y, $boxSize, $boxSize * 0.52)
    $sheenBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($sheenRect.X, $sheenRect.Y),
        [System.Drawing.PointF]::new($sheenRect.X, $sheenRect.Bottom),
        [System.Drawing.Color]::FromArgb(56, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(0, 255, 255, 255))
    $g.FillRectangle($sheenBrush, $sheenRect)
    $g.Clip = $oldClip

    # 4. Fresnel Rim Border (top-left brighter catch-light)
    $rimBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($rect.X, $rect.Y),
        [System.Drawing.PointF]::new($rect.Right, $rect.Bottom),
        [System.Drawing.Color]::FromArgb(145, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(42, 148, 163, 184))
    $rimPen = New-Object System.Drawing.Pen($rimBrush, [Math]::Max(1.0, $size * 0.032))
    $g.DrawPath($rimPen, $squircle)

    # 5. Crisp Geometric Lightning Bolt
    $s = $size
    $pts = @(
        [System.Drawing.PointF]::new($s * 0.56, $s * 0.19),
        [System.Drawing.PointF]::new($s * 0.30, $s * 0.53),
        [System.Drawing.PointF]::new($s * 0.48, $s * 0.53),
        [System.Drawing.PointF]::new($s * 0.41, $s * 0.81),
        [System.Drawing.PointF]::new($s * 0.70, $s * 0.45),
        [System.Drawing.PointF]::new($s * 0.52, $s * 0.45)
    )
    $boltPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $boltPath.AddPolygon($pts)

    # Soft bolt halo
    if ($size -ge 32) {
        $haloPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(55, 56, 189, 248), [Math]::Max(1.5, $size * 0.06))
        $haloPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $g.DrawPath($haloPen, $boltPath)
        $haloPen.Dispose()
    }

    $boltBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        [System.Drawing.PointF]::new($s * 0.30, $s * 0.19),
        [System.Drawing.PointF]::new($s * 0.70, $s * 0.81),
        [System.Drawing.Color]::FromArgb(255, 125, 211, 252),
        [System.Drawing.Color]::FromArgb(255, 37, 99, 235))
    $g.FillPath($boltBrush, $boltPath)

    $boltEdge = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 224, 242, 254), [Math]::Max(0.75, $size * 0.015))
    $boltEdge.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($boltEdge, $boltPath)

    # Cleanup GDI objects
    $boltEdge.Dispose()
    $boltBrush.Dispose()
    $boltPath.Dispose()
    $rimPen.Dispose()
    $rimBrush.Dispose()
    $sheenBrush.Dispose()
    $glowBrush.Dispose()
    $glowPath.Dispose()
    $bgBrush.Dispose()
    $squircle.Dispose()
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return $ms.ToArray()
}

$sizes = @(16, 32, 48, 64, 128, 256)
$frames = @()
foreach ($sz in $sizes) {
    $frames += ,@($sz, (Render-IconFrame -size $sz))
}

# Write multi-resolution PNG-backed .ico file
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)

# ICONDIR: reserved(2)=0, type(2)=1, count(2)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$frames.Count)

$offset = 6 + (16 * $frames.Count)
foreach ($frame in $frames) {
    $sz = [int]$frame[0]
    $png = [byte[]]$frame[1]
    $dimByte = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }

    $bw.Write($dimByte)            # bWidth
    $bw.Write($dimByte)            # bHeight
    $bw.Write([byte]0)             # bColorCount
    $bw.Write([byte]0)             # bReserved
    $bw.Write([uint16]1)           # wPlanes
    $bw.Write([uint16]32)          # wBitCount
    $bw.Write([uint32]$png.Length) # dwBytesInRes
    $bw.Write([uint32]$offset)     # dwImageOffset

    $offset += $png.Length
}

foreach ($frame in $frames) {
    $bw.Write([byte[]]$frame[1])
}

$bw.Flush()
$bw.Dispose()
$fs.Dispose()

$info = Get-Item $icoPath
Write-Host "Generated multi-resolution icon: $icoPath ($($info.Length) bytes, frames: $($sizes -join ','))" -ForegroundColor Green
