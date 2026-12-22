# Generates src\CursorCage.ico (16-256 px) and docs\icon.png for CursorCage using System.Drawing (no extra installs).
# Usage: powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1
# Design: cyan->indigo rounded square, white corner brackets (the cage) around a mouse pointer.
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot

function New-RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Render-Icon([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.Clear([System.Drawing.Color]::Transparent)
    $small = $s -le 32
    $m = if ($small) { 0 } else { $s * 0.06 }
    $rad = $s * 0.22
    $tile = New-RoundRect $m $m ($s - 2 * $m) ($s - 2 * $m) $rad

    if (-not $small) {
        $sh = New-RoundRect $m ($m + $s * 0.02) ($s - 2 * $m) ($s - 2 * $m) $rad
        $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(60, 0, 0, 0))), $sh)
    }
    $sky = [System.Drawing.Color]::FromArgb(0x22, 0xD3, 0xEE); $vio = [System.Drawing.Color]::FromArgb(0x63, 0x66, 0xF1)
    $gb = New-Object System.Drawing.Drawing2D.LinearGradientBrush ((New-Object System.Drawing.RectangleF 0, 0, $s, $s)), $sky, $vio, 45.0
    $g.FillPath($gb, $tile)

    # soft highlight on the upper half
    $g.SetClip($tile)
    $hl = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(34, 255, 255, 255))
    $g.FillEllipse($hl, - $s * 0.3, - $s * 0.75, $s * 1.6, $s * 1.17)
    $g.ResetClip()

    $white = [System.Drawing.Brushes]::White
    $k = if ($small) { 1.25 } else { 1.0 }
    # cage: four thick corner brackets
    $lw = $s * 0.065 * $k
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $lw
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
    $x0 = $s * 0.20; $y0 = $s * 0.20; $x1 = $s * 0.80; $y1 = $s * 0.80; $L = $s * 0.17
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF $x0, ($y0 + $L)), (New-Object System.Drawing.PointF $x0, $y0), (New-Object System.Drawing.PointF ($x0 + $L), $y0)))
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF ($x1 - $L), $y0), (New-Object System.Drawing.PointF $x1, $y0), (New-Object System.Drawing.PointF $x1, ($y0 + $L))))
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF $x1, ($y1 - $L)), (New-Object System.Drawing.PointF $x1, $y1), (New-Object System.Drawing.PointF ($x1 - $L), $y1)))
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF ($x0 + $L), $y1), (New-Object System.Drawing.PointF $x0, $y1), (New-Object System.Drawing.PointF $x0, ($y1 - $L))))
    # mouse pointer in the middle
    $u = $s * 0.0205 * $k
    $tx = $s * 0.385; $ty = $s * 0.30
    if ($small) { $tx = $s * 0.38; $ty = $s * 0.29 }
    $pts = @(@(0, 0), @(0, 17), @(4.2, 13.2), @(7, 19.5), @(9.6, 18.4), @(6.9, 12.3), @(12.3, 12.3))
    $poly = [System.Drawing.PointF[]]($pts | ForEach-Object { New-Object System.Drawing.PointF ($tx + $_[0] * $u), ($ty + $_[1] * $u) })
    $shadow = [System.Drawing.PointF[]]($pts | ForEach-Object { New-Object System.Drawing.PointF ($tx + $_[0] * $u + $s * 0.012), ($ty + $_[1] * $u + $s * 0.02) })
    if (-not $small) { $g.FillPolygon((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(70, 0x10, 0x12, 0x3F))), $shadow) }
    $g.FillPolygon($white, $poly)
    $g.Dispose()
    return $bmp
}

function Get-DibBytes([System.Drawing.Bitmap]$b) {
    $w = $b.Width; $h = $b.Height
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([int]40); $bw.Write([int]$w); $bw.Write([int]($h * 2)); $bw.Write([int16]1); $bw.Write([int16]32)
    $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $h - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $b.GetPixel($x, $y)
            $bw.Write([byte]$c.B); $bw.Write([byte]$c.G); $bw.Write([byte]$c.R); $bw.Write([byte]$c.A)
        }
    }
    $maskRow = [int]([math]::Ceiling($w / 32.0) * 4)
    $bw.Write((New-Object byte[] ($maskRow * $h)))
    $bw.Flush()
    return $ms.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$images = @()
foreach ($n in $sizes) {
    # render large and downsample for smooth edges
    $big = Render-Icon ([math]::Max(256, $n * 4))
    $bmp = New-Object System.Drawing.Bitmap $n, $n, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($big, 0, 0, $n, $n); $g.Dispose(); $big.Dispose()
    if ($n -eq 256) {
        $ms = New-Object System.IO.MemoryStream; $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $data = $ms.ToArray()
        $bmp.Save((Join-Path $root 'docs\icon.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    } else { $data = Get-DibBytes $bmp }
    $images += , @($n, $data)
    $bmp.Dispose()
}

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $n = $img[0]; $len = $img[1].Length
    $dim = if ($n -ge 256) { 0 } else { $n }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$len); $w.Write([int]$offset)
    $offset += $len
}
foreach ($img in $images) { $w.Write([byte[]]$img[1]) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $root 'src\CursorCage.ico'), $out.ToArray())
Write-Output "Wrote src\CursorCage.ico and docs\icon.png"


