# Gera o icone do Risca (recursos\Risca.ico e recursos\icone.png).
# Desenho: quadrado preto arredondado com tres linhas de lista,
# a do meio riscada por um traco branco.
# Uso: powershell -ExecutionPolicy Bypass -File ferramentas\gerar-icone.ps1

Add-Type -AssemblyName System.Drawing
$raiz = Split-Path -Parent $PSScriptRoot
$saida = Join-Path $raiz "recursos"
New-Item -ItemType Directory -Force $saida | Out-Null

function Desenhar([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # Fundo: quadrado arredondado preto com borda sutil
    $m = [Math]::Max(0.5, $s * 0.02)
    $r = $s * 0.24
    $w = $s - 2 * $m
    $caminho = New-Object System.Drawing.Drawing2D.GraphicsPath
    $caminho.AddArc($m, $m, 2*$r, 2*$r, 180, 90)
    $caminho.AddArc($m + $w - 2*$r, $m, 2*$r, 2*$r, 270, 90)
    $caminho.AddArc($m + $w - 2*$r, $m + $w - 2*$r, 2*$r, 2*$r, 0, 90)
    $caminho.AddArc($m, $m + $w - 2*$r, 2*$r, 2*$r, 90, 90)
    $caminho.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 14, 14, 14))), $caminho)
    $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 54, 54, 54)), ([Math]::Max(1.0, $s * 0.012))), $caminho)

    # Linhas da lista (cinza)
    $esp = [Math]::Max(1.4, $s * 0.055)
    $cinza = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 92, 92, 92)), $esp
    $cinza.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $cinza.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($cinza, [single]($s*0.30), [single]($s*0.31), [single]($s*0.70), [single]($s*0.31))
    $g.DrawLine($cinza, [single]($s*0.30), [single]($s*0.69), [single]($s*0.58), [single]($s*0.69))
    $g.DrawLine($cinza, [single]($s*0.30), [single]($s*0.50), [single]($s*0.64), [single]($s*0.50))

    # O risco (branco, mais grosso e mais comprido)
    $branco = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 240, 240, 240)), ([Math]::Max(2.0, $s * 0.10))
    $branco.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $branco.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($branco, [single]($s*0.22), [single]($s*0.52), [single]($s*0.78), [single]($s*0.48))

    $g.Dispose()
    return $bmp
}

function ComoPng($bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return ,$ms.ToArray()
}

# Bitmap no formato DIB de 32 bits usado dentro do .ico (tamanhos menores que 256)
function ComoDib($bmp) {
    $s = $bmp.Width
    $ret = New-Object System.Drawing.Rectangle 0, 0, $s, $s
    $dados = $bmp.LockBits($ret, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bytes = New-Object byte[] ($s * $s * 4)
    [System.Runtime.InteropServices.Marshal]::Copy($dados.Scan0, $bytes, 0, $bytes.Length)
    $bmp.UnlockBits($dados)
    $linhaMascara = [int]([Math]::Ceiling($s / 32.0) * 4)
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([int]40); $bw.Write([int]$s); $bw.Write([int]($s * 2))
    $bw.Write([int16]1); $bw.Write([int16]32); $bw.Write([int]0)
    $bw.Write([int]($s * $s * 4 + $linhaMascara * $s))
    $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $s - 1; $y -ge 0; $y--) { $bw.Write($bytes, $y * $s * 4, $s * 4) }
    $bw.Write((New-Object byte[] ($linhaMascara * $s)))
    $bw.Flush()
    return ,$ms.ToArray()
}

$tamanhos = 16, 20, 24, 32, 40, 48, 64, 128, 256
$imagens = @()
foreach ($t in $tamanhos) {
    $bmp = Desenhar $t
    if ($t -ge 256) { $imagens += ,(ComoPng $bmp) } else { $imagens += ,(ComoDib $bmp) }
    if ($t -eq 256) { $bmp.Save((Join-Path $saida "icone.png"), [System.Drawing.Imaging.ImageFormat]::Png) }
    $bmp.Dispose()
}

$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([int16]0); $bw.Write([int16]1); $bw.Write([int16]$tamanhos.Count)
$deslocamento = 6 + 16 * $tamanhos.Count
for ($i = 0; $i -lt $tamanhos.Count; $i++) {
    $t = $tamanhos[$i]
    $lado = if ($t -ge 256) { 0 } else { $t }
    $bw.Write([byte]$lado); $bw.Write([byte]$lado); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([int16]1); $bw.Write([int16]32)
    $bw.Write([int]$imagens[$i].Length); $bw.Write([int]$deslocamento)
    $deslocamento += $imagens[$i].Length
}
foreach ($img in $imagens) { $bw.Write($img) }
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $saida "Risca.ico"), $ms.ToArray())
"Icone gerado em $saida"
