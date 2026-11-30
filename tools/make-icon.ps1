<#
.SYNOPSIS
  MD Viewer 앱 아이콘(app.ico, 16~256px)과 README용 app-256.png 를 만든다.

.EXAMPLE
  .\tools\make-icon.ps1
#>
param([string]$OutDir = (Join-Path $PSScriptRoot '..\src\MdViewer\Assets'))
Add-Type -AssemblyName System.Drawing
$OutDir = (Resolve-Path $OutDir).Path
$Out = Join-Path $OutDir 'app.ico'

function New-IconPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([System.Drawing.Color]::Transparent)

    $r = [single]($size * 0.18)
    $pad = [single]($size * 0.04)
    $w = [single]($size - 2 * $pad)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($pad, $pad, 2 * $r, 2 * $r, 180, 90)
    $path.AddArc($pad + $w - 2 * $r, $pad, 2 * $r, 2 * $r, 270, 90)
    $path.AddArc($pad + $w - 2 * $r, $pad + $w - 2 * $r, 2 * $r, 2 * $r, 0, 90)
    $path.AddArc($pad, $pad + $w - 2 * $r, 2 * $r, 2 * $r, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF $size, $size), ([System.Drawing.Color]::FromArgb(255, 37, 99, 235)), ([System.Drawing.Color]::FromArgb(255, 30, 64, 175))
    $g.FillPath($brush, $path)

    # "M" + 아래 화살표 (Markdown 마크)
    $white = [System.Drawing.Brushes]::White
    $font = New-Object System.Drawing.Font 'Segoe UI', ([single]($size * 0.46)), ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
    $g.DrawString('M', $font, $white, (New-Object System.Drawing.RectangleF 0, ([single]($size * 0.02)), ([single]($size * 0.66)), $size), $sf)

    $ax = [single]($size * 0.74); $top = [single]($size * 0.30); $bot = [single]($size * 0.70)
    $sw = [single]([Math]::Max(1.5, $size * 0.07))
    $pen = New-Object System.Drawing.Pen $white, $sw
    $g.DrawLine($pen, $ax, $top, $ax, [single]($bot - $size * 0.08))
    $hw = [single]($size * 0.12)
    $tri = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF ($ax - $hw), ([single]($bot - $size * 0.14))),
        (New-Object System.Drawing.PointF ($ax + $hw), ([single]($bot - $size * 0.14))),
        (New-Object System.Drawing.PointF $ax, $bot))
    $g.FillPolygon($white, $tri)
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return ,$ms.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) { ,(New-IconPng $s) }

$fs = [System.IO.File]::Create($Out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $data = $pngs[$i]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length); $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($data in $pngs) { $bw.Write($data) }
$bw.Close()
[System.IO.File]::WriteAllBytes((Join-Path $OutDir 'app-256.png'), $pngs[$sizes.Count - 1])
Write-Output "생성: $Out, app-256.png"
