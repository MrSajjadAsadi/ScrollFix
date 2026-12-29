param(
    [string]$OutputPath = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$icoPath = Join-Path $root "src\app.ico"
if (-not (Test-Path $icoPath)) {
    Write-Host "Generating app.ico..."
    Add-Type -AssemblyName System.Drawing

    function New-IconPngBytes([int]$size) {
        $bmp = New-Object System.Drawing.Bitmap($size, $size)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = $size * 0.06
        $bgSize = $size - $pad * 2
        $rad = $size * 0.24
        $d = $rad * 2

        $bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $bgPath.AddArc($pad, $pad, $d, $d, 180, 90)
        $bgPath.AddArc($pad + $bgSize - $d, $pad, $d, $d, 270, 90)
        $bgPath.AddArc($pad + $bgSize - $d, $pad + $bgSize - $d, $d, $d, 0, 90)
        $bgPath.AddArc($pad, $pad + $bgSize - $d, $d, $d, 90, 90)
        $bgPath.CloseFigure()

        $rect = New-Object System.Drawing.RectangleF($pad, $pad, $bgSize, $bgSize)
        $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $rect,
            [System.Drawing.Color]::FromArgb(20, 184, 166),
            [System.Drawing.Color]::FromArgb(13, 148, 136),
            [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
        $g.FillPath($brush, $bgPath)

        $mx = $size * 0.27; $my = $size * 0.17; $mw = $size * 0.46; $mh = $size * 0.66
        $md = $mw * 0.96
        $mPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $mPath.AddArc($mx, $my, $md, $md, 180, 90)
        $mPath.AddArc($mx + $mw - $md, $my, $md, $md, 270, 90)
        $mPath.AddArc($mx + $mw - $md, $my + $mh - $md, $md, $md, 0, 90)
        $mPath.AddArc($mx, $my + $mh - $md, $md, $md, 90, 90)
        $mPath.CloseFigure()

        $penW = [Math]::Max(1.4, $size * 0.075)
        $mPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, $penW)
        $g.DrawPath($mPen, $mPath)

        $wx = $size * 0.43; $wy = $size * 0.29; $ww = $size * 0.14; $wh = $size * 0.22
        $wd = $ww
        $wPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $wPath.AddArc($wx, $wy, $wd, $wd, 180, 90)
        $wPath.AddArc($wx + $ww - $wd, $wy, $wd, $wd, 270, 90)
        $wPath.AddArc($wx + $ww - $wd, $wy + $wh - $wd, $wd, $wd, 0, 90)
        $wPath.AddArc($wx, $wy + $wh - $wd, $wd, $wd, 90, 90)
        $wPath.CloseFigure()
        $wBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
        $g.FillPath($wBrush, $wPath)

        $cx = $size * 0.50; $cy = $size * 0.63; $cw = $size * 0.10; $ch = $size * 0.07
        $cPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, [Math]::Max(1.3, $size * 0.065))
        $cPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $cPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $cPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $pts = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF(($cx - $cw), ($cy + $ch))),
            (New-Object System.Drawing.PointF($cx, ($cy - $ch * 0.5))),
            (New-Object System.Drawing.PointF(($cx + $cw), ($cy + $ch)))
        )
        $g.DrawLines($cPen, $pts)

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $bytes = $ms.ToArray()

        $ms.Dispose(); $cPen.Dispose(); $wBrush.Dispose(); $wPath.Dispose()
        $mPen.Dispose(); $mPath.Dispose(); $brush.Dispose(); $bgPath.Dispose()
        $g.Dispose(); $bmp.Dispose()
        return ,$bytes
    }

    $sizes = @(16, 32, 48, 256)
    $pngList = @()
    foreach ($s in $sizes) {
        $pngList += ,(New-IconPngBytes $s)
    }

    $fs = [System.IO.File]::Create($icoPath)
    $bw = New-Object System.IO.BinaryWriter($fs)
    $bw.Write([UInt16]0)             # reserved
    $bw.Write([UInt16]1)             # type = ICO
    $bw.Write([UInt16]$sizes.Count)  # image count

    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $s = $sizes[$i]
        $data = $pngList[$i]
        $bw.Write([Byte]$(if ($s -ge 256) { 0 } else { $s }))
        $bw.Write([Byte]$(if ($s -ge 256) { 0 } else { $s }))
        $bw.Write([Byte]0)   # color count
        $bw.Write([Byte]0)   # reserved
        $bw.Write([UInt16]1) # planes
        $bw.Write([UInt16]32)# bit count
        $bw.Write([UInt32]$data.Length)
        $bw.Write([UInt32]$offset)
        $offset += $data.Length
    }
    for ($i = 0; $i -lt $pngList.Count; $i++) {
        $bw.Write([Byte[]]$pngList[$i])
    }
    $bw.Dispose()
    $fs.Dispose()
}

$srcFiles = Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" | ForEach-Object { $_.FullName }
if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $outExe = Join-Path $root "ScrollFix.exe"
} else {
    $outExe = $OutputPath
    $outDir = Split-Path -Parent $outExe
    if (-not [string]::IsNullOrWhiteSpace($outDir) -and -not (Test-Path $outDir)) {
        New-Item -ItemType Directory -Force -Path $outDir | Out-Null
    }
}

Write-Host "Building ScrollFix.exe..."
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 `
    /win32icon:$icoPath `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /out:$outExe $srcFiles

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$sizeKB = [Math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Built successfully: $outExe ($sizeKB KB)"
