Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(650,494)
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode='AntiAlias'
function New-ArtBrush($hex){[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$hex"))}
$ink=New-ArtBrush '240F30';$sun=New-ArtBrush 'FFF5C3';$red=New-ArtBrush 'F54B1C';$gold=New-ArtBrush 'FFBE34'
$g.Clear($ink.Color)
$g.FillRectangle([Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(0,0),[Drawing.Point]::new(560,430),$ink.Color,[Drawing.Color]::DarkSlateBlue),0,0,650,494)
$rand=[Random]::new(321)
foreach($i in 1..36){
 $x=$rand.Next(-250,750);$y=$rand.Next(0,650)
 $g.DrawLine([Drawing.Pen]::new($ink,$rand.Next(2,13)),$x,$y,($x+260),($y-170))
}
$g.TranslateTransform(310,362)
$g.RotateTransform(-17)
$g.FillRectangle($ink,-450,-58,900,122)
$g.FillRectangle((New-ArtBrush '5BB6D7'),-450,-45,900,86)
$g.FillRectangle((New-ArtBrush 'D9FCFF'),-450,-45,900,28)
$g.FillRectangle((New-ArtBrush '306594'),-450,-8,900,49)
$g.DrawLine([Drawing.Pen]::new([Drawing.Color]::White,7),-450,-45,450,-45)
$g.ResetTransform()
foreach($i in 1..70){
 $x=$rand.Next(0,650);$y=$rand.Next(0,494);$r=$rand.Next(2,9)
 $g.FillEllipse($gold,$x,$y,($r*2),$r)
}
function Add-FlameWing($x,$y,$angle,$size){
 $g.ResetTransform()
 $g.TranslateTransform($x,$y)
 $g.RotateTransform($angle)
 $g.ScaleTransform($size,$size)
 foreach($j in 1..2){
  $p=[Drawing.Drawing2D.GraphicsPath]::new()
  $p.AddBezier(0,0,18,-107,142,-107,204,-159)
  $p.AddBezier(204,-159,183,-44,136,-3,74,1)
  $p.AddBezier(74,1,153,29,83,77,104,112)
  $p.AddBezier(104,112,36,91,16,49,0,0)
  $g.DrawPath([Drawing.Pen]::new($ink,26),$p)
  $g.FillPath($red,$p)
  $g.DrawPath([Drawing.Pen]::new($gold,10),$p)
  $q=[Drawing.Drawing2D.GraphicsPath]::new()
  $q.AddBezier(6,-3,46,-69,108,-70,154,-105)
  $q.AddBezier(154,-105,99,-37,111,-36,6,-3)
  $g.FillPath($gold,$q)
  $g.DrawBezier([Drawing.Pen]::new($sun,10),8,-5,57,-65,109,-58,153,-103)
  $g.FillEllipse($gold,41,15,29,37)
  $g.FillEllipse($sun,125,-48,15,15)
  $g.DrawBezier([Drawing.Pen]::new($sun,5),0,-26,0,-44,16,-76,35,-83)
  $g.ScaleTransform(-1,1)
 }
 $g.FillEllipse($ink,-14,-41,28,102)
 $g.FillEllipse($sun,-6,-34,12,82)
}
Add-FlameWing 121 272 -24 .24
Add-FlameWing 548 379 21 .29
Add-FlameWing 92 414 -34 .15
Add-FlameWing 348 198 10 .93
$b.Save("$pwd/Art/Cards/ButterflyVeil.png",[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$b.Dispose()

