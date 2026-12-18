# Encode the transparent sprite atlas in Godot's raw RGBA8 texture format.
Add-Type -AssemblyName System.Drawing
$image=[Drawing.Bitmap]::new("$PSScriptRoot\Zhongli.png")
try {
 if($image.Width -ne 1254 -or $image.Height -ne 1254){throw 'Unexpected atlas dimensions'}
 $rect=[Drawing.Rectangle]::new(0,0,1254,1254)
 $data=$image.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 try {
  $bytes=[byte[]]::new($data.Stride*$image.Height)
  [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$bytes,0,$bytes.Length)
  [IO.Directory]::CreateDirectory("$PSScriptRoot\obj")|Out-Null
  [IO.File]::WriteAllBytes("$PSScriptRoot\obj\atlas.bgra",$bytes)
 }finally{$image.UnlockBits($data)}
}finally{$image.Dispose()}
$sizes=@{}
foreach($sheet in @((Get-ChildItem "$PSScriptRoot/EventArt" -Filter *.png);(Get-ChildItem "$PSScriptRoot/Portraits" -Filter *.png);(Get-Item "$PSScriptRoot/Emperor.png","$PSScriptRoot/Poster.png","$PSScriptRoot/Icons.png","$PSScriptRoot/Back.png","$PSScriptRoot/Relics.png"))){
 $image=[Drawing.Bitmap]::new($sheet.FullName)
 try {
  $rect=[Drawing.Rectangle]::new(0,0,$image.Width,$image.Height)
  $data=$image.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
  try {
   $bytes=[byte[]]::new($data.Stride*$image.Height)
   [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$bytes,0,$bytes.Length)
   [IO.File]::WriteAllBytes("$PSScriptRoot/obj/$($sheet.BaseName).bgra",$bytes)
   $sizes[$sheet.BaseName]=@($image.Width,$image.Height)
  }finally{$image.UnlockBits($data)}
 }finally{$image.Dispose()}
}
$sizes|ConvertTo-Json -Compress|Set-Content "$PSScriptRoot/obj/sizes.json" -Encoding utf8



