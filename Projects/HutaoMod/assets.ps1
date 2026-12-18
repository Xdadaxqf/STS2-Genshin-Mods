$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force obj/tex | Out-Null
Get-ChildItem Art -Recurse -Filter *.png | ForEach-Object {
 $b=[Drawing.Bitmap]::FromFile($_.FullName)
 $w=$b.Width;$h=$b.Height
 $a=$b.LockBits([Drawing.Rectangle]::new(0,0,$w,$h),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $bytes=New-Object byte[] ($a.Stride*$h)
 [Runtime.InteropServices.Marshal]::Copy($a.Scan0,$bytes,0,$bytes.Length)
 $b.UnlockBits($a);$b.Dispose()
 $file=[IO.BinaryWriter]::new([IO.File]::Create("$pwd/obj/tex/$($_.BaseName).raw"))
 $file.Write([int]$w);$file.Write([int]$h);$file.Write($bytes);$file.Dispose()
}
node make.cjs
if($LASTEXITCODE){throw "pck"}
