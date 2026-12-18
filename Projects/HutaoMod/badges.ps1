Add-Type -AssemblyName System.Drawing
foreach($name in 'FarShore','LastEmber'){
 $bitmap=[Drawing.Bitmap]::new(128,128)
 $g=[Drawing.Graphics]::FromImage($bitmap)
 $g.SmoothingMode='AntiAlias'
 $g.TranslateTransform(64,64)
 $ink=[Drawing.ColorTranslator]::FromHtml('#30172A')
 $gold=[Drawing.ColorTranslator]::FromHtml('#FFDD88')
 $danger=$name -eq 'LastEmber'
 $g.FillEllipse([Drawing.SolidBrush]::new($ink),-55,-55,110,110)
 $g.DrawEllipse([Drawing.Pen]::new($gold,4),-50,-50,100,100)
 $brush=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(0,-52),[Drawing.Point]::new(0,6),[Drawing.Color]::OrangeRed,[Drawing.Color]::DarkRed)
 foreach($i in 0..4){
  $path=[Drawing.Drawing2D.GraphicsPath]::new()
  if($danger){
   $path.AddBezier(0,2,-34,-24,-5,-31,0,-61)
   $path.AddBezier(0,-61,24,-36,23,-12,0,2)
  }else{
   $path.AddBezier(0,0,-42,-30,-15,-57,0,-44)
   $path.AddBezier(0,-44,15,-57,42,-30,0,0)
  }
  $g.FillPath($brush,$path)
  $g.DrawPath([Drawing.Pen]::new($ink,5),$path)
  $g.DrawLine([Drawing.Pen]::new($gold,4),0,0,0,-24)
  $g.FillEllipse([Drawing.SolidBrush]::new($gold),-4,-28,8,8)
  $g.RotateTransform(72)
 }
 $g.FillEllipse([Drawing.SolidBrush]::new($gold),-12,-12,24,24)
 if($danger){
  $g.DrawLine([Drawing.Pen]::new($ink,19),0,-24,0,7)
  $g.DrawLine([Drawing.Pen]::new([Drawing.Color]::Cornsilk,11),0,-23,0,6)
  $g.FillEllipse([Drawing.Brushes]::Cornsilk,-7,16,14,14)
 }
 $bitmap.Save("$pwd/Art/Status/$name.png",[Drawing.Imaging.ImageFormat]::Png)
 $g.Dispose();$bitmap.Dispose()
}
