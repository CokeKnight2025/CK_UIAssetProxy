# Run with pwsh from the project root. Source proofs are never modified.
param([string] $Output = "Assets/Atlas", [int] $Seed = 41317)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$art = @([Drawing.Bitmap]::new("$PSScriptRoot/Goods.png"),[Drawing.Bitmap]::new("$PSScriptRoot/Oddities.png"))
$colors=@('196480','A64033','397757','6A519B','934B24','19695D','964467','485DAB')
function New-CargoBrush([string]$hex) {
    [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$hex))
}
$paper=New-CargoBrush 'FFF0C4'
$ink=New-CargoBrush '283E54'
$stamp=New-CargoBrush 'FFD853'
$pal=@($colors | ForEach-Object {New-CargoBrush $_})
# One shuffled set per page. With 4px padding on each side this costs
# 10,796 pixels per sprite on average (previously 10,816 for uniform 96px).
$rng=[Random]::new($Seed)
$sizes=@(
    (56,56),(64,64),(72,72),(80,80),(88,88),(96,96),(120,120),(152,152),
    (88,56),(56,88),(104,64),(64,104),(128,80),(80,128),(160,96),(96,160)
)
function Draw-Good($g,$id,$x,$y,$size){
    $im=$art[$id -shr 6]
    $w=$im.Width/8
    $h=$im.Height/8
    $rect=[Drawing.Rectangle]::new($x,$y,$size,$size)
    $g.DrawImage($im,$rect,[single](($id%8)*$w+1),[single]((($id -shr 3)%8)*$h+1),[single]($w-2),[single]($h-2),[Drawing.GraphicsUnit]::Pixel)
}
try {
  for ($id=0;$id -lt 4096;$id++){
    if (($id%16) -eq 0) {
        for ($i=$sizes.Length-1;$i -gt 0;$i--) {
            $j=$rng.Next($i+1)
            $sizes[$i],$sizes[$j]=$sizes[$j],$sizes[$i]
        }
    }
    $dir=Join-Path $Output ('post{0:d2}' -f ($id -shr 6))
    if (($id%64) -eq 0){[IO.Directory]::CreateDirectory($dir) | Out-Null}
    $v=$id -shr 7
    $a=$id%128
    $b=($a+3*$v)%128
    $width,$height=$sizes[$id%16]
    $bmp=[Drawing.Bitmap]::new($width,$height)
    $g=[Drawing.Graphics]::FromImage($bmp)
    try {
      $g.InterpolationMode='HighQualityBicubic'
      $g.SmoothingMode='AntiAlias'
      $g.Clear($paper.Color)
      # Draw directly from the original art. Expand the wrapping and move
      # the stamp along the long axis, keeping both illustrations circular.
      $scale=[Math]::Min($width,$height)/96.0
      $g.ScaleTransform($scale,$scale)
      $cw=[int]($width/$scale)
      $ch=[int]($height/$scale)
      if ($v -eq 0){Draw-Good $g $a (($cw-96)/2) (($ch-96)/2) 96}
      else {
        # Each combo parcel contains a different pair of goods.
        $border=$pal[$v%8]
        $g.FillRectangle($border,0,0,$cw,$ch)
        $g.FillRectangle($paper,3,3,($cw-6),($ch-6))
        $g.FillRectangle($border,0,($ch-23),$cw,9)
        $g.FillRectangle($border,($cw-22),0,8,$ch)
        $main=67; $badge=51
        if ($cw -ne $ch) { $main=85; $badge=66 }
        Draw-Good $g $a 5 5 $main
        $x=$cw-$badge; $y=$ch-$badge
        $g.FillEllipse($ink,$x,$y,$badge,$badge)
        $g.FillEllipse($stamp,($x+2),($y+2),($badge-4),($badge-4))
        $clip=[Drawing.Drawing2D.GraphicsPath]::new()
        $clip.AddEllipse(($x+4),($y+4),($badge-8),($badge-8))
        $g.SetClip($clip)
        Draw-Good $g $b ($x+4) ($y+4) ($badge-8)
        $clip.Dispose()
      }
      $bmp.Save((Join-Path $dir ('item{0:d4}.png' -f $id)),[Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose();$bmp.Dispose() }
  }
} finally {foreach($obj in ($art+$pal+@($paper,$stamp,$ink))){$obj.Dispose()}}

