using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class SovereignRig {
 readonly Node2D dust=new(){Name="StoneAsh"};
 readonly ShaderMaterial royal=new();
 float exit;
 void Materials(){
  var shader=new Shader{Code="""
shader_type canvas_item;
uniform float death=0.;
uniform float form=0.;
uniform bool emperor=false;
uniform int weapon_layer=0;
varying vec2 pos;
void vertex(){pos=VERTEX;}
void fragment(){
 if(weapon_layer!=0){
  vec2 px=UV*vec2(940.,1673.);
  float d=px.x+.555*px.y-723.;
  // Follow the flared spearhead where it touches the inside of the coat.
  float edgeX=775.-.56*px.y;
  edgeX+=13.*smoothstep(1160.,1192.,px.y);
  edgeX-=10.*smoothstep(1205.,1235.,px.y);
  bool tip=px.y>839. && px.x<min(274.,max(93.,edgeX));
  bool tail=px.y<324. && abs(d)<64. && px.x>562.;
  if((weapon_layer==1 && (tip||tail)) || (weapon_layer==2 && !tip) || (weapon_layer==3 && !tail)) discard;
 }
 float height=clamp(-pos.y/1250.,0.,1.);
 float grain=0.;
 float near1=9.;
 float near2=9.;
 if(death>0.){
  vec2 uv=pos/35.;
  for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
   vec2 cell=floor(uv)+vec2(float(i),float(j));
   vec2 point=fract(sin(vec2(dot(cell,vec2(17.9,83.1)),dot(cell,vec2(41.3,12.54))))*741.3);
   float d=distance(uv,cell+.12+.76*point);
   if(d<near1){near2=near1;near1=d;grain=point.x;}
   else near2=min(near2,d);
  }
 }
 float mask=smoothstep(.02,.22,form-height*.74);
 float stone=smoothstep(.0,.08,death-height*.26);
 float edge=death-.45-(1.-height)*.34-.14*grain;
 float l=dot(COLOR.rgb,vec3(.3,.6,.1));
 vec3 rock=vec3(.77,.74,.68)*(.16+.58*l+.18*grain);
 rock=mix(rock,vec3(.96,.62,.19),.55*(1.-smoothstep(.0,.045,near2-near1))*smoothstep(.20,.50,death));
 COLOR.rgb=mix(COLOR.rgb,rock,stone)+vec3(1.,.61,.12)*(4.*mask*(1.-mask)+.66*(1.-smoothstep(.0,.028,abs(edge))));
 COLOR.a*=(emperor?mask:1.-mask)*(1.-smoothstep(-.015,.04,edge));
}
"""};
  mantle.Shader=shader;royal.Shader=shader;royal.SetShaderParameter("emperor",true);
  body.AddChild(dust);dust.Draw+=()=>{
   for(int i=0;i<135;i++){
    float h=(i*.618034f)%1,life=Math.Clamp((exit-.39f-(1-h)*.35f)*3.9f,0,1);
    if(life<=0||life>=1)continue;
    var pos=new Vector2((110+125*(1-h))*Sin(45*i)+life*300*Cos(i*13),-1200*h-life*(147+110*Sin(i)));
    var x=Vector2.Right.Rotated(i+life*4)*(6+i%17)*(1-life);var y=x.Orthogonal()*1.4f;
    dust.DrawColoredPolygon([pos-x,pos-y,pos+x,pos+y],new Color(new Color(i%4==0?"ffce6a":"897765"),1-life));
   }
  };
 }
 void Morph(float fall,float t,float lean){
  exit=fall;
  warBody?.SetShaderParameter("death",fall);
  warBody?.SetShaderParameter("form",ascended);
  mantle.SetShaderParameter("death",fall);royal.SetShaderParameter("death",fall);
  mantle.SetShaderParameter("form",ascended);royal.SetShaderParameter("form",ascended);
  hand.Modulate=new Color(1,1,1,(1-Mathf.SmoothStep(.34f,.59f,ascended))*(1-Mathf.SmoothStep(.05f,.39f,fall)));
  ward.Modulate=corona.Modulate=new Color(1,1,1,1-Mathf.SmoothStep(0,.33f,fall));
  dust.Visible=fall>0&&fall<1;
  if(dust.Visible)dust.QueueRedraw();
  if(ascended>0)emperor.Update(v=>{
   var q=(v-new Vector2(629,1585))*.79f;
   float weight=1-Mathf.SmoothStep(520,1340,v.Y);
   float hem=(1-Mathf.SmoothStep(130,558,v.X))*Mathf.SmoothStep(235,610,v.Y);
   return q.Lerp((q+Vector2.Down*690).Rotated(lean*.7f)-Vector2.Down*690,weight)+
    new Vector2(0,-7*weight*Sin(1.57f*t))+new Vector2(-9*Cos(2*t),-70+56*Sin(2.6f*t-v.X*.009f)-58*burst)*hem;
  });
 }
}


