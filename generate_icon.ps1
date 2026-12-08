$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$projDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$previewPath = Join-Path $projDir "icon_preview.png"
$icoPath = Join-Path $projDir "app.ico"

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-MasterIcon {
    $sz = 1024
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # 1. Subtle soft outer shadow under squircle
    for ($i = 4; $i -ge 1; $i--) {
        $pad = 44 - $i * 4
        $shadowPath = New-RoundedRectPath ($pad) ($pad + 14 + $i * 3) ($sz - $pad * 2) ($sz - $pad * 2) 225
        $alpha = [int](18 - $i * 3)
        $sb = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($alpha, 10, 25, 60))
        $g.FillPath($sb, $shadowPath)
        $sb.Dispose()
        $shadowPath.Dispose()
    }

    # 2. Main Windows 11 Fluent Blue Gradient Squircle
    $margin = 48
    $rectSize = $sz - $margin * 2
    $bgPath = New-RoundedRectPath $margin $margin $rectSize $rectSize 215
    $bgRect = New-Object System.Drawing.RectangleF($margin, $margin, $rectSize, $rectSize)
    $p1 = New-Object System.Drawing.PointF($margin, $margin)
    $p2 = New-Object System.Drawing.PointF(($margin + $rectSize), ($margin + $rectSize))
    $c1 = [System.Drawing.Color]::FromArgb(255, 24, 152, 245)
    $c2 = [System.Drawing.Color]::FromArgb(255, 11, 74, 168)
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($p1, $p2, $c1, $c2)
    $cb = New-Object System.Drawing.Drawing2D.ColorBlend(3)
    $cb.Colors = @(
        [System.Drawing.Color]::FromArgb(255, 42, 168, 255),
        [System.Drawing.Color]::FromArgb(255, 0, 112, 214),
        [System.Drawing.Color]::FromArgb(255, 14, 66, 156)
    )
    $cb.Positions = @(0.0, 0.52, 1.0)
    $bgBrush.InterpolationColors = $cb
    $g.FillPath($bgBrush, $bgPath)

    # Soft top-left Fluent highlight sheen clipped to squircle
    $state = $g.Save()
    $g.SetClip($bgPath)
    $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glowPath.AddEllipse(-80, -140, 760, 680)
    $glowBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
    $glowBrush.CenterColor = [System.Drawing.Color]::FromArgb(72, 180, 238, 255)
    $glowBrush.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 180, 238, 255))
    $g.FillPath($glowBrush, $glowPath)
    $glowBrush.Dispose()
    $glowPath.Dispose()
    $g.Restore($state)

    # Subtle inner top glass rim
    $rimPath = New-RoundedRectPath ($margin + 4) ($margin + 4) ($rectSize - 8) ($rectSize - 8) 211
    $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(65, 255, 255, 255), 6)
    $g.DrawPath($rimPen, $rimPath)
    $rimPen.Dispose()
    $rimPath.Dispose()

    # 3. Microsoft Store Shopping Bag (shifted slightly top-left for balanced composition with swap badge)
    $bagX = 192
    $bagY = 308
    $bagW = 540
    $bagH = 448

    # Bag handle (crisp white arch)
    $handlePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(245, 255, 255, 255), 46)
    $handlePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $handlePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    # Soft handle shadow
    $handleShadowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(40, 8, 35, 90), 50)
    $g.DrawArc($handleShadowPen, $bagX + 145, $bagY - 122, 250, 240, 180, 180)
    $g.DrawArc($handlePen, $bagX + 145, $bagY - 132, 250, 240, 180, 180)
    $handleShadowPen.Dispose()
    $handlePen.Dispose()

    # Bag body soft drop shadow
    $bagShadow = New-RoundedRectPath ($bagX + 8) ($bagY + 22) $bagW $bagH 76
    $bagShadowBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(52, 8, 30, 80))
    $g.FillPath($bagShadowBr, $bagShadow)
    $bagShadowBr.Dispose()
    $bagShadow.Dispose()

    # Bag body (pure white to soft ice-blue Fluent surface)
    $bagPath = New-RoundedRectPath $bagX $bagY $bagW $bagH 74
    $bp1 = New-Object System.Drawing.PointF($bagX, $bagY)
    $bp2 = New-Object System.Drawing.PointF($bagX, ($bagY + $bagH))
    $bc1 = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)
    $bc2 = [System.Drawing.Color]::FromArgb(255, 226, 239, 255)
    $bagBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($bp1, $bp2, $bc1, $bc2)
    $g.FillPath($bagBrush, $bagPath)
    $bagBrush.Dispose()

    # Subtle bag top band highlight
    $bagTopPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 255, 255, 255), 6)
    $g.DrawPath($bagTopPen, $bagPath)
    $bagTopPen.Dispose()
    $bagPath.Dispose()

    # 4. Iconic 4-Color Fluent Windows Grid centered inside the shopping bag
    $tileSize = 98
    $tileGap = 20
    $gridW = $tileSize * 2 + $tileGap
    $gx = $bagX + ($bagW - $gridW) / 2 - 14
    $gy = $bagY + ($bagH - $gridW) / 2 + 6
    $tileRadius = 16

    $tiles = @(
        @{ X = $gx; Y = $gy; Color = [System.Drawing.Color]::FromArgb(255, 242, 80, 34) },
        @{ X = $gx + $tileSize + $tileGap; Y = $gy; Color = [System.Drawing.Color]::FromArgb(255, 127, 186, 0) },
        @{ X = $gx; Y = $gy + $tileSize + $tileGap; Color = [System.Drawing.Color]::FromArgb(255, 0, 164, 239) },
        @{ X = $gx + $tileSize + $tileGap; Y = $gy + $tileSize + $tileGap; Color = [System.Drawing.Color]::FromArgb(255, 255, 185, 0) }
    )
    foreach ($t in $tiles) {
        $tp = New-RoundedRectPath $t.X $t.Y $tileSize $tileSize $tileRadius
        $tb = New-Object System.Drawing.SolidBrush($t.Color)
        $g.FillPath($tb, $tp)
        $tb.Dispose()
        $tp.Dispose()
    }

    # 5. Floating Account-Switch Badge (Bottom-Right Emerald/Teal Circle + Bold Dual Swap Arrows)
    $badgeR = 178
    $badgeCx = 742
    $badgeCy = 742
    $bx = $badgeCx - $badgeR
    $by = $badgeCy - $badgeR
    $bd = $badgeR * 2

    # Soft shadow behind badge
    $bShadBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(75, 5, 32, 65))
    $g.FillEllipse($bShadBr, $bx + 4, $by + 16, $bd, $bd)
    $bShadBr.Dispose()

    # Crisp white outer separation ring
    $ringBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 255, 255))
    $g.FillEllipse($ringBr, $bx - 14, $by - 14, $bd + 28, $bd + 28)
    $ringBr.Dispose()

    # Vibrant emerald-teal gradient circle
    $gp1 = New-Object System.Drawing.PointF($bx, $by)
    $gp2 = New-Object System.Drawing.PointF(($bx + $bd), ($by + $bd))
    $gc1 = [System.Drawing.Color]::FromArgb(255, 24, 208, 164)
    $gc2 = [System.Drawing.Color]::FromArgb(255, 5, 138, 102)
    $badgeBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($gp1, $gp2, $gc1, $gc2)
    $g.FillEllipse($badgeBrush, $bx, $by, $bd, $bd)
    $badgeBrush.Dispose()

    # Bold crisp dual horizontal swap arrows inside badge (super readable even at 16x16!)
    $arrowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 34)
    $arrowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arrowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arrowPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    # Top arrow pointing RIGHT (-->)
    $ay1 = $badgeCy - 46
    $axLeft = $badgeCx - 86
    $axRight = $badgeCx + 82
    $g.DrawLine($arrowPen, $axLeft, $ay1, $axRight, $ay1)
    $g.DrawLine($arrowPen, $axRight - 42, $ay1 - 40, $axRight, $ay1)
    $g.DrawLine($arrowPen, $axRight - 42, $ay1 + 40, $axRight, $ay1)

    # Bottom arrow pointing LEFT (<--)
    $ay2 = $badgeCy + 48
    $axLeft2 = $badgeCx - 82
    $axRight2 = $badgeCx + 86
    $g.DrawLine($arrowPen, $axRight2, $ay2, $axLeft2, $ay2)
    $g.DrawLine($arrowPen, $axLeft2 + 42, $ay2 - 40, $axLeft2, $ay2)
    $g.DrawLine($arrowPen, $axLeft2 + 42, $ay2 + 40, $axLeft2, $ay2)

    $arrowPen.Dispose()
    $bgBrush.Dispose()
    $bgPath.Dispose()
    $g.Dispose()
    return $bmp
}

function Resize-HighQuality {
    param([System.Drawing.Bitmap]$src, [int]$targetSize)
    $dst = New-Object System.Drawing.Bitmap($targetSize, $targetSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($dst)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($src, 0, 0, $targetSize, $targetSize)
    $g.Dispose()
    return $dst
}

function Write-MultiResIco {
    param([System.Drawing.Bitmap]$master, [int[]]$sizes, [string]$outPath)
    $pngBlobs = @()
    foreach ($s in $sizes) {
        $resized = Resize-HighQuality $master $s
        $ms = New-Object System.IO.MemoryStream
        $resized.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngBlobs += ,@{ Size = $s; Data = $ms.ToArray() }
        $ms.Dispose()
        $resized.Dispose()
    }

    $fs = [System.IO.File]::Create($outPath)
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        # ICONDIR header (6 bytes)
        $bw.Write([uint16]0)                 # Reserved
        $bw.Write([uint16]1)                 # Type: 1 = ICO
        $bw.Write([uint16]$pngBlobs.Count)   # Count

        $offset = 6 + (16 * $pngBlobs.Count)
        foreach ($item in $pngBlobs) {
            $dimByte = if ($item.Size -ge 256) { [byte]0 } else { [byte]$item.Size }
            $bw.Write($dimByte)              # Width
            $bw.Write($dimByte)              # Height
            $bw.Write([byte]0)               # ColorCount
            $bw.Write([byte]0)               # Reserved
            $bw.Write([uint16]1)             # Planes
            $bw.Write([uint16]32)            # BitCount
            $bw.Write([uint32]$item.Data.Length)
            $bw.Write([uint32]$offset)
            $offset += $item.Data.Length
        }
        foreach ($item in $pngBlobs) {
            $bw.Write($item.Data)
        }
    } finally {
        $bw.Dispose()
        $fs.Dispose()
    }
}

$master = Render-MasterIcon
try {
    $preview = Resize-HighQuality $master 256
    $preview.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $preview.Dispose()

    Write-MultiResIco $master @(256, 128, 64, 48, 32, 16) $icoPath
    Write-Host "Icon generated: $icoPath" -ForegroundColor Green
    Get-Item $icoPath, $previewPath | Select-Object Name, Length
} finally {
    $master.Dispose()
}
