Add-Type -AssemblyName System.Drawing
foreach($name in 'VeilStock','VeilProgress','VeilGuard'){
 $b=[Drawing.Bitmap]::new(128,128)
 $g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.TranslateTransform(64,64)
 function New-VeilBrush($hex){[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$hex"))}
 $ink=New-VeilBrush '281C35';$sun=New-VeilBrush 'FFECAB'
 $g.FillEllipse($ink,-56,-56,112,112)
 if($name -eq 'VeilProgress'){
  $g.FillPie((New-VeilBrush 'EC5946'),-49,-49,98,98,-90,188)
  $g.FillEllipse($ink,-39,-39,78,78)
  $p=[Drawing.Drawing2D.GraphicsPath]::new()
  $p.AddBezier(0,-35,-69,52,69,52,0,-35)
  $g.FillPath((New-VeilBrush 'FF6852'),$p)
  $g.DrawArc([Drawing.Pen]::new($sun,5),-14,-5,25,25,30,100)
 }else{
  $guard=$name -eq 'VeilGuard'
  $color=if($guard){New-VeilBrush '76EFE1'}else{New-VeilBrush 'FF9C29'}
  if($guard){
   $g.DrawPolygon([Drawing.Pen]::new($color,8),[Drawing.Point[]]@([Drawing.Point]::new(0,-55),[Drawing.Point]::new(51,-37),[Drawing.Point]::new(42,20),[Drawing.Point]::new(0,56),[Drawing.Point]::new(-42,20),[Drawing.Point]::new(-51,-37)))
   $g.ScaleTransform(.69,.69)
  }
  foreach($i in 1..2){
   $p=[Drawing.Drawing2D.GraphicsPath]::new()
   $p.AddBezier(1,6,7,-23,35,-38,54,-42)
   $p.AddBezier(54,-42,50,-10,45,7,1,6)
   $g.FillPath($color,$p)
   $g.FillEllipse($color,5,9,32,26)
   $g.DrawLine([Drawing.Pen]::new($sun,5),4,4,40,-27)
   $g.DrawLine([Drawing.Pen]::new($sun,3),0,-6,11,-27)
   $g.ScaleTransform(-1,1)
  }
  $g.FillEllipse($sun,-5,-10,10,36)
 }
 $b.Save("$pwd/Art/Status/$name.png",[Drawing.Imaging.ImageFormat]::Png)
 $g.Dispose();$b.Dispose()
}
