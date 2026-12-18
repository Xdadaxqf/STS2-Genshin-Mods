Add-Type -AssemblyName System.Drawing
# Map icon textures encode only coverage. NBossMapPoint supplies both colors.
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
public static class InkMask {
 public static void Convert(byte[] raw,int w,int h, bool outline) {
  var ext=new bool[w*h];var q=new Queue<int>();
  Action<int> push=i=>{if(!ext[i] && raw[4*i+3]<90){ext[i]=true;q.Enqueue(i);}};
  push(0);
  while(q.Count>0){
   int i=q.Dequeue();
   if(i>=w)push(i-w);if(i<ext.Length-w)push(i+w);
   if(i%w>0)push(i-1);if(i%w<w-1)push(i+1);
  }
  for(int i=0;i<w*h;i++){
   int j=i*4;raw[j]=raw[j+1]=raw[j+2]=255;
   if(!outline)continue;
   bool fill=!ext[i];
   for(int dy=-4;dy<=4&&!fill;dy++)for(int dx=-4;dx<=4;dx++){
    int x=i%w+dx,y=i/w+dy;
    if(dx*dx+dy*dy<=16 && x>=0&&x<w&&y>=0&&y<h&&!ext[y*w+x]){fill=true;break;}
   }
   raw[j+3]=(byte)(fill?255:0);
  }
 }
}
"@
$im=[Drawing.Image]::FromFile("$pwd/BossInk.png")
foreach($layer in 'duel_mark','duel_back'){
 $w=350;$h=300
 $b=[Drawing.Bitmap]::new($w,$h)
 $c=[Drawing.Graphics]::FromImage($b)
 $c.InterpolationMode='HighQualityBicubic';$c.PixelOffsetMode='Half'
 $c.DrawImage($im,0,0,$w,$h);$c.Dispose()
 $lock=$b.LockBits([Drawing.Rectangle]::new(0,0,$w,$h),3,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $buf=[byte[]]::new($w*$h*4)
 [Runtime.InteropServices.Marshal]::Copy($lock.Scan0,$buf,0,$buf.Length)
 [InkMask]::Convert($buf,$w,$h,$layer -eq 'duel_back')
 [Runtime.InteropServices.Marshal]::Copy($buf,0,$lock.Scan0,$buf.Length)
 $b.UnlockBits($lock);$b.Save("$pwd/GoldArt/$layer.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()
}
$im.Dispose()
