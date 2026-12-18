Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force obj,obj/Illustrations|Out-Null
function Export-Texture([Drawing.Bitmap]$bitmap,[string]$name){
 $w=$bitmap.Width
 $h=$bitmap.Height
 $d=$bitmap.LockBits([Drawing.Rectangle]::new(0,0,$w,$h),1,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 try{
  $buf=New-Object byte[] ($w*$h*4+8)
  [BitConverter]::GetBytes([int]$w).CopyTo($buf,0)
  [BitConverter]::GetBytes([int]$h).CopyTo($buf,4)
  [Runtime.InteropServices.Marshal]::Copy($d.Scan0,$buf,8,$w*$h*4)
  [IO.File]::WriteAllBytes("$pwd/obj/$name.raw",$buf)
 }finally{$bitmap.UnlockBits($d)}
}
$b=[Drawing.Bitmap]::FromFile((Resolve-Path Ei.png))
try{Export-Texture $b ei}finally{$b.Dispose()}
$b=[Drawing.Bitmap]::FromFile((Resolve-Path Poster.png))
try{Export-Texture $b poster}finally{$b.Dispose()}
$b=[Drawing.Bitmap]::FromFile((Resolve-Path Visitor.png))
try{Export-Texture $b visitor}finally{$b.Dispose()}
foreach($art in 'Camp','Face'){
 $b=[Drawing.Bitmap]::FromFile((Resolve-Path "$art.png"))
 try{Export-Texture $b $art}finally{$b.Dispose()}
}
# Atlas rectangles are in reading order, with a narrow bleed allowance at internal seams.
foreach($sheet in 0..8){
 if($sheet -eq 5){continue}
 $file="Art/0$sheet.png"
 $bitmap=[Drawing.Bitmap]::FromFile((Resolve-Path $file))
 try{
  $columns=if($sheet -eq 3){1}elseif($sheet -eq 5){2}else{4}
  $rows=if($sheet -eq 3){1}elseif($sheet -in 4,5){2}else{3}
  $pad=if($sheet -notin 3,4){4}else{0}
  for($j=0;$j -lt $rows;$j++){
   for($i=0;$i -lt $columns;$i++){
    $key=if($sheet -eq 5){"event$($j*2+$i)"}elseif($sheet -ge 6){"card$(37+12*($sheet-6)+$j*4+$i)"}elseif($sheet -eq 4){"relic$($j*4+$i)"}else{"card$($sheet*12+$j*4+$i)"}
    $x=[math]::Round($bitmap.Width*$i/$columns)+$pad
    $y=[math]::Round($bitmap.Height*$j/$rows)+$pad
    $right=[math]::Round($bitmap.Width*($i+1)/$columns)-$pad
    $bottom=[math]::Round($bitmap.Height*($j+1)/$rows)-$pad
    $box=[Drawing.Rectangle]::FromLTRB($x,$y,$right,$bottom)
    $cell=$bitmap.Clone($box,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try{
     Export-Texture $cell $key
     $cell.Save("$pwd/obj/Illustrations/$key.png",[Drawing.Imaging.ImageFormat]::Png)
    }finally{$cell.Dispose()}
   }
  }
 }finally{$bitmap.Dispose()}
}
# Dedicated art for the late cards and previously similar motifs.
function Import-CardSheet([string]$file,[int[]]$ids,[int]$cols,[int[]]$edges){
 $atlas=[Drawing.Bitmap]::FromFile((Resolve-Path $file))
 try{
  for($i=0;$i -lt $ids.Count;$i++){
   $id=$ids[$i]; $row=[int][Math]::Floor($i/$cols); $col=$i%$cols
   $left=[int]($atlas.Width*$col/$cols)+2
   $top=$edges[$row]+2
   $w=[int]($atlas.Width/$cols)-4
   $h=$edges[$row+1]-$top-2
   if($cols -eq 4){$outW=400;$outH=304}
   else{
    $outW=500;$outH=380
    if($id -in 30,47,52,66){$top+=42;$h-=84}
    if($id -eq 85){$h-=75}
    if($id -eq 58){$h-=56}
   }
   $cell=[Drawing.Bitmap]::new($outW,$outH)
   $pen=[Drawing.Graphics]::FromImage($cell)
   try{
    $pen.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $pen.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half
    $pen.DrawImage($atlas,[Drawing.Rectangle]::new(0,0,$outW,$outH),[Drawing.Rectangle]::new($left,$top,$w,$h),[Drawing.GraphicsUnit]::Pixel)
    Export-Texture $cell "card$id"
    $cell.Save("$pwd/obj/Illustrations/card$id.png",[Drawing.Imaging.ImageFormat]::Png)
   }finally{$pen.Dispose();$cell.Dispose()}
  }
 }finally{$atlas.Dispose()}
}
Import-CardSheet 'Art/09.png' (73..84) 4 @(0,312,626,941)
Import-CardSheet 'Art/10.png' @(30,47,52,66,85,58) 3 @(0,512,1024)
. ./trophies.ps1
$index=0
foreach($id in 'Statue','Puppet','Sweet','Spring'){
 $path=Resolve-Path "EventArt/$id.png"
 $b=[Drawing.Bitmap]::FromFile($path)
 try{Export-Texture $b "event$index"}finally{$b.Dispose()}
 Copy-Item -LiteralPath $path -Destination "obj/Illustrations/event$index.png" -Force
 $index++
}
$b=[Drawing.Bitmap]::FromFile((Resolve-Path Hands.png))
try{Export-Texture $b hands}finally{$b.Dispose()}
$sheet=[Drawing.Bitmap]::FromFile((Resolve-Path Art/Ancients.png))
try{
 foreach($i in 0,1){
  $rect=[Drawing.Rectangle]::new(($i*$sheet.Width/2+4),($sheet.Height/2+4),($sheet.Width/2-8),($sheet.Height/2-8))
  $cell=$sheet.Clone($rect,$sheet.PixelFormat)
  try{Export-Texture $cell ("card"+(86+$i));$cell.Save("$pwd/obj/Illustrations/card$(86+$i).png",[Drawing.Imaging.ImageFormat]::Png)}finally{$cell.Dispose()}
 }
}finally{$sheet.Dispose()}
node generate.cjs








