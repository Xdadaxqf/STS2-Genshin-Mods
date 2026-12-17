using Godot;
using static System.MathF;
namespace GeoMod;

// Six crossing stone splines. Split at the core so occlusion stays coherent as the seal turns.
internal static class GeoKnot{
 internal static void Draw(Node2D layer,Vector2 origin,float radius,float angle,float light,bool orbit){
  Vector3 Rotate(Vector3 v)=>v.Rotated(Vector3.Up,angle).Rotated(Vector3.Right,.50f+.14f*Sin(angle*2)).Rotated(Vector3.Back,-.38f);
  Vector2 P(Vector3 v)=>origin+new Vector2(v.X,v.Y)*radius;
  Color gold=new("ffb918"),pale=new("fff98d"),dark=new("562923");
  for(int i=8;i>0;i--)layer.DrawCircle(origin,radius*(.48f+i*.18f),new Color(gold,.025f+.032f*light));
  var axes=new[]{Rotate(Vector3.Right),Rotate(Vector3.Down),Rotate(Vector3.Back)};
  var pieces=new List<(Vector3 pos,Vector3 u,Vector3 v,Vector3 w,int part)>(18);
  for(int i=0;i<3;i++)foreach(int s in new[]{-1,1}){
   Vector3 axis=axes[i],across=axes[(i+1)%3],depth=axes[(i+2)%3];
   Vector3 center=across*(s*.36f)+depth*(s*.075f);
   float slide=.055f*(1-light);
   foreach(int end in new[]{-1,1}){
    float extent=(s==end?1.11f:.90f)+slide;
    pieces.Add((center+axis*(end*(extent+.43f)*.5f),axis*((extent-.43f)*.5f),across*.224f,depth*.227f,1));
   }
   pieces.Add((center,axis*.43f,across*.201f,depth*.204f,0));
  }
  pieces.Sort((a,b)=>a.pos.Z.CompareTo(b.pos.Z));
  foreach(var block in pieces){
   var (center,u,v,w,part)=block;
   Face(u,v,w);Face(v,w,u);Face(w,u,v);
   void Face(Vector3 normal,Vector3 x,Vector3 y){
    if(normal.Z<0)normal=-normal;
    var n=normal.Normalized();if(n.Z<.018f)return;
    Vector3 c=center+normal;
    Vector2 A(float a,float b)=>P(c+x*a+y*b);
    float l=Math.Clamp(.42f-.53f*n.Y-.24f*n.X+.17f*light,0,1);
    Color color=part==0?gold.Lerp(pale,l):dark.Lerp(new Color("e9a04a"),l);
    Vector2[] corners=[A(-1,-1),A(1,-1),A(1,1),A(-1,1)];
    layer.DrawColoredPolygon(corners,color);
    if(part==0)return;
    var width=radius*.028f;
    layer.DrawPolyline([..corners,corners[0]],new Color("462021"),width,true);
    layer.DrawLine(corners[0],corners[1],new Color("ffcf52"),width,true);
    if(n.Z>.33f){
     layer.DrawPolyline([A(-.76f,.72f),A(-.76f,-.65f),A(.68f,-.65f),A(.68f,.20f),A(-.1f,.20f)],new Color("ffcf64"),width*1.25f,true);
    }
   }
  }
  for(int i=5;i>0;i--)layer.DrawCircle(origin,radius*i*.124f,new Color(pale,.048f+light*.069f));
  if(!orbit)return;
  for(int j=0;j<8;j++){
   float q=angle*1.7f+j*PI/4;
   var p=origin+new Vector2(Cos(q),.65f*Sin(q)).Rotated(-.38f)*radius*(1.6f+.1f*Sin(q*2));
   var x=Vector2.Right*radius*.044f;var y=Vector2.Down*radius*.092f;
   layer.DrawColoredPolygon([p-x,p-y,p+x,p+y],new Color(pale,.16f+.55f*light));
  }
 }
}
