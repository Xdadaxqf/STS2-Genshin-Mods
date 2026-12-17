$ErrorActionPreference="Stop"
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
New-Item -ItemType Directory -Force obj,Art|Out-Null
node draw.cjs
foreach($f in Get-ChildItem obj/04.xaml){
 $canvas=[Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText($f.FullName))
 $canvas.Measure([Windows.Size]::new($canvas.Width,$canvas.Height))
 $canvas.Arrange([Windows.Rect]::new(0,0,$canvas.Width,$canvas.Height))
 $canvas.UpdateLayout()
 $rt=[Windows.Media.Imaging.RenderTargetBitmap]::new($canvas.Width,$canvas.Height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $rt.Render($canvas)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($rt))
 $out=[IO.File]::Create("$pwd/Art/$($f.BaseName).png")
 try{$enc.Save($out)}finally{$out.Dispose()}
}


