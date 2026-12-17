using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class SovereignRig {
 // Both outfits use the same joint positions. The material follows source UVs,
 // so the ascending light stays on the coat even during an attack.
 readonly ShaderMaterial mantle=new();
 readonly Node2D corona=new(){Name="ImperialSeal"};
 bool empowered;
 float transition,ascended,burst;
 internal static void Crown(Node? visuals,bool on){
  if(visuals!=null&&rigs.TryGetValue(visuals,out var r))r.empowered=on;
 }
 void PrepareCrown(){
  body.AddChild(corona);
  corona.Draw+=DrawCrown;
  corona.Visible=false;
 }
 void Ascend(float dt){
  float before=transition;
  transition=Math.Clamp(transition+(empowered?1:-1)*dt/1.18f,0,1);
  if(transition==0&&before==0)return;
  ascended=Mathf.SmoothStep(0,1,transition);
  burst=Pow(Sin(PI*transition),3);
  corona.Visible=transition>0;
  corona.QueueRedraw();
 }
 void DrawCrown(){
  float a=ascended*(.48f+.22f*Sin(time*1.65f)),t=time,b=burst;
  Vector2 c=new(0,-872);
  var amber=new Color("ffbd45");var white=new Color("fff3c4");
  Color Tint(Color color,float alpha)=>new(color,Math.Clamp(alpha,0,1));
  Vector2 Dir(float v)=>Vector2.Right.Rotated(v);
  float radius=(339+9*Sin(t*2))*(.64f+.36f*ascended)+65*b;
  // Segmented lacquer and gold solar wheel behind the shoulders.
  for(int i=0;i<11;i++)corona.DrawCircle(c,radius*(.64f+i*.072f),Tint(amber,(.022f*a+.085f*b)*(1-i/12f)));
  for(int i=0;i<8;i++){
   float theta=i*PI/4+t*.14f;
   Vector2 n=Dir(theta),s=n.Orthogonal();
   Vector2 m=c+n*radius;
   corona.DrawArc(c,radius,theta+.074f,theta+.71f,16,Tint(amber,a*.9f),5,true);
   corona.DrawArc(c,radius-21,theta+.106f,theta+.68f,16,Tint(white,a*.7f),2,true);
   float len=i%2==0?59:35;
   Vector2[] mark=[m+n*len,m+s*22,m-n*len,m-s*22];
   corona.DrawColoredPolygon(mark,Tint(new Color("674026"),a));
   corona.DrawPolyline([..mark,mark[0]],Tint(amber,a),5,true);
   corona.DrawLine(m-n*14,m+n*14,Tint(white,a),8,true);
   var v=Dir(-t*.1f+i*PI/4);
   corona.DrawLine(c+v*(radius-50),c+v*(radius-81),Tint(amber,a*.82f),6,true);
  }
  // Long split sashes arc behind the waist with delayed waves along each hem.
  foreach(int k in new[]{-1,1}){
   var edge=new Vector2[27];var other=new Vector2[27];
   for(int i=0;i<=26;i++){
    float f=i/26f;
    float x=k*(37+(k<0?602:425)*f);
    float y=-684+209*Sin(f*PI)-ascended*157*f-113*b*f+f*85*Sin(t*2.7f+k-6*f);
    var mid=new Vector2(x,y);
    float width=37*(1-f*f)*(1+.38f*Cos(8*f-t));
    edge[i]=mid+Vector2.Down*width;other[i]=mid-Vector2.Down*width;
   }
   for(int i=0;i<25;i++)
    corona.DrawColoredPolygon([edge[i],other[i],other[i+1],edge[i+1]],Tint(i<14?new Color("b46a1e"):amber,a*.82f));
   corona.DrawPolyline(edge,Tint(white,a),5,true);
   corona.DrawPolyline(other,Tint(amber,a),4,true);
  }
  for(int i=0;i<28;i++){
   float f=(i*.618f+t*(.22f+.03f*(i%5)))%1;
   float side=i%2==0?-1:1;
   Vector2 point=new(side*(160+((i*43)%310)+41*Sin(4*f+t+i)),-85-f*1090);
   float op=Sin(f*PI)*(.9f*a+b);
   var span=new Vector2(side*(5+b*18),-16-b*220);
   corona.DrawLine(point,point+span,Tint(amber,op*.74f),5+b*6,true);
   if(i%3==0){
    Vector2 x=Dir(i+t)*15,y=x.Orthogonal()*1.65f;
    corona.DrawColoredPolygon([point-x,point-y,point+x,point+y],Tint(amber,op));
   }
  }
 }
}


