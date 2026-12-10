param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$frames = foreach ($size in @(16, 24, 32, 48, 64)) {
    $bitmap = [Drawing.Bitmap]::new($size, $size)
    $drawing = [Drawing.Graphics]::FromImage($bitmap)
    $background = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(29, 87, 108))
    $key = [Drawing.SolidBrush]::new([Drawing.Color]::White)
    $canvas = [IO.MemoryStream]::new()
    try {
        $drawing.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $drawing.ScaleTransform($size / 32.0, $size / 32.0)
        $drawing.FillEllipse($background, 1, 1, 30, 30)
        $drawing.FillRectangle($key, 7, 10, 18, 12)
        foreach ($x in @(9, 13, 17, 21)) {
            $drawing.FillRectangle($background, $x, 12, 2, 2)
            $drawing.FillRectangle($background, $x, 15, 2, 2)
        }
        $drawing.FillRectangle($background, 11, 18, 10, 2)
        $bitmap.Save($canvas, [Drawing.Imaging.ImageFormat]::Png)
        [pscustomobject]@{ Size = $size; Bytes = $canvas.ToArray() }
    } finally {
        $canvas.Dispose()
        $key.Dispose()
        $background.Dispose()
        $drawing.Dispose()
        $bitmap.Dispose()
    }
}

$writer = [IO.BinaryWriter]::new([IO.File]::Create($Path))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    foreach ($frame in $frames) {
        $writer.Write([byte]$frame.Size)
        $writer.Write([byte]$frame.Size)
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$frame.Bytes.Length)
        $writer.Write([int]$offset)
        $offset += $frame.Bytes.Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame.Bytes) }
} finally { $writer.Dispose() }
