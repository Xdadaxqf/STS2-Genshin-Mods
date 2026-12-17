using Godot;
using static System.MathF;
namespace GeoMod;


// Three orthogonal pairs of interlocked bars, viewed in orthographic projection.
// Opposite cells have identical dimensions, with point symmetry about the origin.
internal static class PalmSeal {
 static Vector3 Turn(Vector3 v,float t)=>v
  .Rotated(Vector3.Up,-.60f+.23f*Sin(t*1.23f))
  .Rotated(Vector3.Right,.53f+.19f*Cos(t))
  .Rotated(Vector3.Back,.53f+.24f*Sin(t*.91f));
 static Vector2 XY(Vector3 v)=>new(v.X,v.Y);
 internal record struct Piece(Vector3 C,Vector3 U,Vector3 V,Vector3 W,bool Light,int End);
 internal static IEnumerable<Piece> Layout(float phase,float breath){
  var x=Turn(Vector3.Right,phase);var y=Turn(Vector3.Down,phase);var z=Turn(Vector3.Back,phase);
  float d=.71f+.05f*(1-breath);
  for(int k=-1;k<=1;k++)for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
   int a=i*Sign(x.Z),b=j*Sign(y.Z),c=k*Sign(z.Z);
   if(a*b*c!=0){
    yield return new((a*x+b*y+c*z)*d,x*.205f,y*.20f,z*.326f,true,0);
   }else if(c!=0&&b==0)yield return Bar(x,y,z,a,c);
   else if(a!=0&&c==0)yield return Bar(y,z,x,b,a);
   else if(b!=0&&a==0)yield return Bar(z,x,y,c,b);
   else yield return new(Vector3.Zero,x*.33f,y*.33f,z*.33f,true,0);
  }
  static Piece Bar(Vector3 axis,Vector3 narrow,Vector3 deep,int end,int offset)=>
   new(deep*(offset*.706f)+axis*(end*.831f),axis*(end==0?.35f:.481f),narrow*.338f,deep*.338f,false,end);
 }
 public static void Draw(Node2D layer,Vector2 origin,float scale,float phase,float breath){
  Vector2 P(Vector3 p)=>origin+scale*XY(p);
  var sun=new Vector3(-.25f,-.87f,.46f).Normalized();
  Color ink=new("361922"),rim=new("ffc25b"),glow=new("ffb815");
  void Bloom(Vector2 c,float r,float a){
   for(int j=10;j>0;j--)layer.DrawCircle(c,scale*r*j/10,new Color(glow,a*(11-j)/66));
  }
  void Block(Vector3 c,Vector3 u,Vector3 v,Vector3 w,bool light,int end){
   if(light||end*Sign(u.Z)>0)Face(u,v,w,0);Face(v,u,w,1);Face(w,u,v,2);
   void Face(Vector3 normal,Vector3 right,Vector3 down,int side){
    if(normal.Z<0)normal=-normal;
    var n=normal.Normalized();
    if(n.Z<.005f)return;
    Vector2 At(float i,float j)=>P(c+normal+right*i+down*j);
    var corners=new[]{At(-1,-1),At(1,-1),At(1,1),At(-1,1)};
    float l=Clamp01(.08f+.89f*n.Dot(sun));
    Color face=light?new Color("e78106").Lerp(new Color("ffffac"),Clamp01(.16f+.19f*breath+.78f*l)):
       ink.Lerp(new Color("df8334"),l);
    if(side==2)face=light?new Color("ffdb13").Lerp(new Color("fffda2"),breath):new Color("763715").Lerp(new Color("e89a39"),l);
    layer.DrawColoredPolygon(corners,face);
    float line=scale*(light?.021f:.032f);
    layer.DrawPolyline([..corners,corners[0]],light?new Color("ffbc12"):new Color("542517"),line,true);
    if(light){
     layer.DrawLine(corners[0],corners[1],new Color("fff99c"),line,true);
     return;
    }
    if(side==2){
     layer.DrawPolyline([At(-.94f,.91f),At(-.94f,-.91f),At(.94f,-.91f)],rim,line,true);
     if(end==0){
      layer.DrawPolyline([At(0,-.7f),At(.7f,0),At(0,.7f),At(-.7f,0),At(0,-.7f)],ink,line*2,true);
      layer.DrawColoredPolygon([At(0,-.37f),At(.37f,0),At(0,.37f),At(-.37f,0)],new Color("ffe676"));
     }else{
      layer.DrawPolyline([At(.48f*end,-end),At(.48f*end,.08f*end),At(-.22f*end,.08f*end),At(-.22f*end,.82f*end)],ink,line*2.6f,true);
      layer.DrawLine(At(.83f,-.8f),At(.83f,.8f),rim,line,true);
     }
    }else{
     layer.DrawLine(At(-.96f,.92f),At(.96f,.92f),rim,line,true);
     if(side==0&&end!=0)layer.DrawPolyline([At(-.65f,.58f),At(-.65f,-.61f),At(.59f,-.61f),At(.59f,.1f),At(-.08f,.1f)],new Color("d58936"),line*1.3f,true);
    }
   }
  }

  Bloom(origin,2.01f,.21f+.37f*breath);
  foreach(var part in Layout(phase,breath)){
   if(part.Light)Bloom(P(part.C),.69f,.32f+.52f*breath);
   Block(part.C,part.U,part.V,part.W,part.Light,part.End);
  }
  Bloom(origin,.87f,.1f+.16f*breath);
 }
 static float Clamp01(float v)=>Math.Clamp(v,0,1);
}
