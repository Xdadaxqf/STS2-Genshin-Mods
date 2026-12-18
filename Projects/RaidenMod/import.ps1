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
$index=73
foreach($source in 16,27,45,29,34,46,32,47,31,35,18,48){
 Copy-Item "obj/card$source.raw" "obj/card$index.raw"
 Copy-Item "obj/Illustrations/card$source.png" "obj/Illustrations/card$index.png"
 $index++
}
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
node generate.cjs







