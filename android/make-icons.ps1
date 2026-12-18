# Genera los íconos de Android con el mismo diseño de burbujas que Windows.
#  - res/mipmap-*/ic_launcher.png      ícono clásico (fondo con degradé + burbujas)
#  - res/mipmap-*/ic_launcher_fg.png   capa frontal del ícono adaptativo (solo las burbujas)
. "$PSScriptRoot\..\build\logo.ps1"
$res = Join-Path $PSScriptRoot 'res'

$legacy = @{ 'mipmap-mdpi' = 48; 'mipmap-hdpi' = 72; 'mipmap-xhdpi' = 96; 'mipmap-xxhdpi' = 144; 'mipmap-xxxhdpi' = 192 }
foreach ($k in $legacy.Keys) {
    $s = $legacy[$k]
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    Draw-Logo $g $s $true 1.0
    $g.Dispose()
    $dir = Join-Path $res $k
    New-Item -ItemType Directory -Force $dir | Out-Null
    $bmp.Save((Join-Path $dir 'ic_launcher.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# Capa frontal: lienzo de 108 dp; el contenido va dentro de la zona segura (~66 dp centrales).
$fg = @{ 'mipmap-mdpi' = 108; 'mipmap-hdpi' = 162; 'mipmap-xhdpi' = 216; 'mipmap-xxhdpi' = 324; 'mipmap-xxxhdpi' = 432 }
foreach ($k in $fg.Keys) {
    $s = $fg[$k]
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    Draw-Logo $g $s $false 0.66
    $g.Dispose()
    $bmp.Save((Join-Path (Join-Path $res $k) 'ic_launcher_fg.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
Write-Host "Íconos generados en $res"
