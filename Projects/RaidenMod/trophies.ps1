# Vector artwork for the three victory rewards.
function Export-Trophy([int]$id){
 $b=[Drawing.Bitmap]::new(256,256)
 $g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.ScaleTransform(2,2)
 $g.TranslateTransform(64,64)
 function Draw-GemShape($xy,$top,$bottom,$border='1e1036',$width=3){
  $pts=[Drawing.PointF[]]@(for($j=0;$j -lt $xy.Length;$j+=2){[Drawing.PointF]::new($xy[$j],$xy[$j+1])})
  $path=[Drawing.Drawing2D.GraphicsPath]::new()
  $path.AddPolygon($pts)
  $brush=[Drawing.Drawing2D.LinearGradientBrush]::new($path.GetBounds(),[Drawing.ColorTranslator]::FromHtml("#$top"),[Drawing.ColorTranslator]::FromHtml("#$bottom"),[single]85)
  $pen=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml("#$border"),[single]$width)
  $pen.LineJoin='Round'
  $g.FillPath($brush,$path);$g.DrawPath($pen,$path)
  $path.Dispose();$pen.Dispose();$brush.Dispose()
 }
 function Draw-Rim($r,$color,$w){
  $pen=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml("#$color"),[single]$w)
  $g.DrawEllipse($pen,-$r,-$r,2*$r,2*$r);$pen.Dispose()
 }
 try{
  if($id -eq 9){
   Draw-GemShape @(-57,-29,-31,-10,-26,-43,-12,-24,0,-55,12,-24,26,-43,31,-10,57,-29,42,23,0,43,-42,23) fff4a7 b35428
   Draw-GemShape @(-48,-15,-25,1,0,-36,25,1,48,-15,37,18,0,35,-37,18) e197ff 421776
   Draw-GemShape @(-43,15,0,25,43,15,39,31,0,48,-39,31) fff7ac cf672c
   Draw-GemShape @(0,-42,21,3,0,40,-21,3) fffed9 ff9734
   Draw-GemShape @(0,-27,12,3,0,26,-12,3) ffedff 9634ee
   Draw-GemShape @(-1,-19,3,1,-6,7) ffffff faccff fff5ff 1
  }elseif($id -eq 10){
   $g.RotateTransform(31)
   Draw-Rim 40 170f34 20;Draw-Rim 40 f9ca69 15;Draw-Rim 40 6a336c 8
   foreach($i in 1..4){
    Draw-GemShape @(-14,-42,-6,-58,8,-54,17,-39,5,-26,-11,-29) fff8ab ca692f
    Draw-GemShape @(-5,-44,0,-52,7,-42,1,-36) fffaff b756fc
    $g.RotateTransform(90)
   }
   Draw-GemShape @(-21,-34,0,-43,21,-34,19,32,0,42,-21,34) 78f3ff 352086
   Draw-GemShape @(-12,-26,12,-26,7,26,-7,26) 24113e 693686 ffd574 3
   Draw-GemShape @(4,-33,-12,4,-2,2,-6,28,14,-9,4,-7) ffffff 83f6ff 472371 2
  }else{
   Draw-Rim 41 221238 18;Draw-Rim 41 ffbf48 12;Draw-Rim 41 8b3989 5
   foreach($i in 1..8){
    Draw-GemShape @(0,-59,10,-42,0,-24,-10,-42) fff9b6 ce692c
    Draw-GemShape @(0,-51,4,-42,0,-36,-4,-42) ffffff f181ed 5f347b 1
    $g.RotateTransform(45)
   }
   Draw-GemShape @(0,-35,10,-12,31,0,11,11,0,35,-11,11,-31,0,-10,-12) fffed9 f39627
   Draw-GemShape @(0,-23,15,0,0,23,-15,0) ffbaff 9223b3
   Draw-GemShape @(0,-14,4,-2,-4,5) ffffff ffcaff ffffff 1
  }
  Export-Texture $b "relic$id"
  $b.Save("$pwd/obj/Illustrations/relic$id.png",[Drawing.Imaging.ImageFormat]::Png)
 }finally{$g.Dispose();$b.Dispose()}
}
foreach($reward in 9..11){Export-Trophy $reward}
