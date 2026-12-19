param([string]$Out)
Add-Type -AssemblyName System.Drawing
$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([System.Drawing.Color]::Transparent)
    # 外底：黑色圆角方块
    $r = [Math]::Max(2, $s * 0.18)
    function RoundRect($x, $y, $w, $h, $rad) {
        $p = New-Object System.Drawing.Drawing2D.GraphicsPath
        $d = $rad * 2
        $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
        $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
        $p.CloseFigure(); return $p
    }
    $g.FillPath([System.Drawing.Brushes]::Black, (RoundRect 0 0 ($s - 1) ($s - 1) $r))
    # 两张卡片
    $pad = $s * 0.1; $gap = $s * 0.05
    $cw = ($s - 2 * $pad - $gap) / 2; $ch = $cw * 1.25
    $cy = ($s - $ch) / 2
    $card = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 40, 40, 40))
    $txt = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 220, 220, 220))
    $font = New-Object System.Drawing.Font 'Segoe UI', ([float]($ch * 0.62)), ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'; $fmt.LineAlignment = 'Center'
    $digits = '1', '2'
    for ($i = 0; $i -lt 2; $i++) {
        $cx = $pad + $i * ($cw + $gap)
        $g.FillPath($card, (RoundRect $cx $cy $cw $ch ([Math]::Max(1, $cw * 0.12))))
        $rect = New-Object System.Drawing.RectangleF ([float]$cx), ([float]($cy + $ch * 0.04)), ([float]$cw), ([float]$ch)
        $g.DrawString($digits[$i], $font, $txt, $rect, $fmt)
        $g.FillRectangle([System.Drawing.Brushes]::Black, [float]$cx, [float]($cy + $ch / 2 - [Math]::Max(0.5, $s * 0.01)), [float]$cw, [float][Math]::Max(1, $s * 0.02))
    }
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $bmp.Dispose()
}
# 写入 PNG 压缩的 ICO
$fs = [System.IO.File]::Create($Out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$b); $bw.Write([byte]$b); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Close()
"OK $Out"
