using Godot;
using static System.MathF;
namespace GeoMod;

internal static class GeoStar {
 static Texture2D? texture;
 public static void Draw(Node2D layer,Vector2 center,float radius,float spin,float pulse){
  texture??=ResourceLoader.Load<Texture2D>("res://GeoMod/GeoStar.ctex");
  if(texture==null||radius<=0)return;
  for(int j=10;j>0;j--)
   layer.DrawCircle(center,radius*(.78f+.078f*j),new Color(1,.59f,.04f,.018f+.027f*pulse));
  void Ring(int half){
   var pts=new Vector2[33];
   for(int i=0;i<=32;i++){
    float a=(half+i/32f)*PI;
    pts[i]=center+new Vector2(1.36f*Cos(a),.32f*Sin(a)).Rotated(-.34f)*radius;
   }
   layer.DrawPolyline(pts,new Color(1,.85f,.39f,.38f+.32f*pulse),Max(.9f,radius*.015f),true);
   float t=spin*3+half*PI;
   if(Sin(t)*(half==0?1:-1)>0){
    var p=center+new Vector2(1.36f*Cos(t),.32f*Sin(t)).Rotated(-.34f)*radius;
    layer.DrawCircle(p,.043f*radius,new Color("fffac2"));
   }
  }
  Ring(1);
  layer.DrawSetTransform(center,spin,Vector2.One);
  layer.DrawTextureRect(texture,new Rect2(-radius,-radius,2*radius,2*radius),false,new Color(1+.18f*pulse,1+.13f*pulse,1,1));
  layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
  Ring(0);
 }
}
