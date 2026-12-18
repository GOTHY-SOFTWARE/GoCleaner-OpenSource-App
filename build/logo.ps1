# Dibujo del logo de GoCleaner (lo usan build\make-icon.ps1 y android\make-icons.ps1)
Add-Type -AssemblyName System.Drawing

function Draw-Logo([System.Drawing.Graphics]$g, [single]$s, [bool]$withBackground, [single]$scale) {
    $g.SmoothingMode = 'AntiAlias'
    if ($withBackground) {
        $r = [single]($s * 0.46)
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $w = [single]($s - 1)
        $path.AddArc(0, 0, $r, $r, 180, 90); $path.AddArc($w - $r, 0, $r, $r, 270, 90)
        $path.AddArc($w - $r, $w - $r, $r, $r, 0, 90); $path.AddArc(0, $w - $r, $r, $r, 90, 90); $path.CloseFigure()
        $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF $s, $s), ([System.Drawing.Color]::FromArgb(34, 211, 238)), ([System.Drawing.Color]::FromArgb(99, 102, 241))
        $g.FillPath($bg, $path)
        # brillo suave arriba a la izquierda
        $shine = New-Object System.Drawing.Drawing2D.GraphicsPath
        $shine.AddEllipse([single](-$s * 0.25), [single](-$s * 0.35), [single]($s * 0.95), [single]($s * 0.75))
        $pg = New-Object System.Drawing.Drawing2D.PathGradientBrush $shine
        $pg.CenterColor = [System.Drawing.Color]::FromArgb(70, 255, 255, 255)
        $pg.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 255, 255, 255))
        $g.SetClip($path); $g.FillPath($pg, $shine); $g.ResetClip()
    }
    $u = [single]($s * $scale / 256.0)            # unidades sobre una grilla de 256
    $o = [single](($s - 256 * $u) / 2)            # centrado
    function C([single]$cx, [single]$cy, [single]$rad, [System.Drawing.Brush]$b) {
        $g.FillEllipse($b, [single]($o + ($cx - $rad) * $u), [single]($o + ($cy - $rad) * $u), [single](2 * $rad * $u), [single](2 * $rad * $u))
    }
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    C 106 150 64 $white                                                                    # burbuja grande
    # reflejo curvo dentro de la burbuja grande
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(150, 34, 211, 238)), ([single](11 * $u))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawArc($pen, [single]($o + (106 - 42) * $u), [single]($o + (150 - 42) * $u), [single](84 * $u), [single](84 * $u), 195, 70)
    C 186 84 32 (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(240, 255, 255, 255))) # burbuja mediana
    C 200 168 17 (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(210, 255, 255, 255))) # burbuja chica
    # destello de 4 puntas
    $cx = 66; $cy = 58; $R = 26; $k = 6
    $pts = @(
        (New-Object System.Drawing.PointF ([single]($o + $cx * $u)), ([single]($o + ($cy - $R) * $u))),
        (New-Object System.Drawing.PointF ([single]($o + ($cx + $k) * $u)), ([single]($o + ($cy - $k) * $u))),
        (New-Object System.Drawing.PointF ([single]($o + ($cx + $R) * $u)), ([single]($o + $cy * $u))),
        (New-Object System.Drawing.PointF ([single]($o + ($cx + $k) * $u)), ([single]($o + ($cy + $k) * $u))),
        (New-Object System.Drawing.PointF ([single]($o + $cx * $u)), ([single]($o + ($cy + $R) * $u))),
        (New-Object System.Drawing.PointF ([single]($o + ($cx - $k) * $u)), ([single]($o + ($cy + $k) * $u))),
        (New-Object System.Drawing.PointF ([single]($o + ($cx - $R) * $u)), ([single]($o + $cy * $u))),
        (New-Object System.Drawing.PointF ([single]($o + ($cx - $k) * $u)), ([single]($o + ($cy - $k) * $u)))
    )
    $g.FillPolygon($white, [System.Drawing.PointF[]]$pts)
}

