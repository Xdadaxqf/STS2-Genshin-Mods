using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class SovereignRig {
 Skin? form;
 Node2D? warStar,blade,shaft;
 ShaderMaterial? warBody;
 static readonly Vector2 grip=new(274,810);
 const float weaponScale=1444f/1673;
 Node2D Weapon(Texture2D tex,int layer){
  var material=new ShaderMaterial{Shader=mantle.Shader};
  material.SetShaderParameter("weapon_layer",layer);
  var node=new Sprite2D{Texture=tex,Material=material,Centered=false,Offset=-grip,
   Scale=Vector2.One*weaponScale,Visible=false,Name=layer==2?"SpearHead":"SpearShaft"};
  if(layer==3){
   var pole=new Node2D();
   node.AddChild(pole);
   pole.Draw+=()=>{
    var end=new Vector2(304,-493);
    pole.DrawLine(Vector2.Zero,end,new Color("211714"),19,true);
    pole.DrawLine(new Vector2(4,0),end+new Vector2(4,0),new Color("916039"),3,true);
   };
  }
  if(layer==2){
   var neck=new Node2D();
   node.AddChild(neck);
   neck.Draw+=()=>neck.DrawLine(new Vector2(-6,13),new Vector2(-16,32),new Color("2a1b13"),17,true);
  }
  body.AddChild(node);
  return node;
 }
 bool warrior;
 float formAlpha;
 readonly Strand hairWind=new(32,8), fabricWind=new(18,6);
 // Driven, damped joints. Each successive joint follows its parent with a delay.
 sealed class Strand(float spring,float damping){
  readonly float[] offset=new float[9],velocity=new float[9];
  public void Step(float dt,float force){
   int steps=Math.Max(1,(int)Ceiling(dt*120));float h=dt/steps;
   for(int s=0;s<steps;s++)for(int j=1;j<offset.Length;j++){
    float target=.67f*offset[j-1]+force*(.18f+.045f*j);
    velocity[j]+=h*(spring*(target-offset[j])-damping*velocity[j]);
    offset[j]+=h*velocity[j];
   }
  }
  public float At(float t){
   float index=Math.Clamp(t,0,1)*8;int j=Math.Min(7,(int)index);
   return Mathf.Lerp(offset[j],offset[j+1],index-j);
  }
 }
 internal static void SetForm(Node root,CardModel card){
  if(!rigs.TryGetValue(root,out var rig)||card is not (Spear12 or Pact09))return;
  bool war=card is Spear12;
  if(rig.form!=null&&rig.warrior==war)return;
  var tex=ResourceLoader.Load<Texture2D>("res://GeoMod/"+(war?"WarPose":"PatronPose")+".ctex");
  if(tex==null)return;
  // Only fade from the base outfit on the first transformation.
  if(rig.form!=null){rig.form.Alpha=0;rig.form.Release();}
  foreach(var part in new[]{rig.blade,rig.shaft,rig.warStar}){
   if(part==null)continue;
   part.Hide();part.QueueFree();
  }
  rig.blade=rig.shaft=null;
  rig.warStar=null;
  rig.warrior=war;
  if(war)rig.shaft=rig.Weapon(tex,3);
  rig.form=new Skin(rig.body,tex,war?"WarPose":"PatronPose",new Rect2(Vector2.Zero,tex.GetSize()),war?64:32,48);
  if(war){
   rig.warBody??=new ShaderMaterial{Shader=rig.mantle.Shader};
   rig.warBody.SetShaderParameter("weapon_layer",1);
   rig.blade=rig.Weapon(tex,2);
   var star=new Node2D{Name="WarStar",Visible=false};
   rig.body.AddChild(star);
   rig.warStar=star;
   star.Draw+=()=>GeoStar.Draw(star,Vector2.Zero,69,.29f*Sin(rig.time*1.1f),.5f-.5f*Cos(rig.time*1.65f));
  }
  rig.form.Material=war?rig.warBody!:rig.mantle;
  rig.Pose();
 }
 void Wind(float dt){
  if(form==null)return;
  float gust=.68f*Sin(2.28f*time)+.29f*Sin(3.56f*time+.6f)+.24f*Sin(1.14f*time);
  hairWind.Step(dt,gust);fabricWind.Step(dt,gust+.13f*Sin(4*time));
 }
 void PoseForm(float breath,float attack,float cast,float hurt,float guard,float alpha){
  if(form==null)return;
  form.Alpha=alpha;
  bool war=warrior;
  float phase=elapsed/durations["Turn"];
  float summon=action=="Turn"?Mathf.SmoothStep(.05f,.44f,phase)*(1-Mathf.SmoothStep(.68f,1,phase)):0;
  float pointForward=war?0:summon;
  float palmRise=war?44*summon:0;
  float reach=pointForward*20+(war?84:86)*attack-51*hurt-29*guard;
  float lift=19*attack-(war?33:45)*cast+22*hurt+35*guard;
  float angle=pointForward*.012f+(war?.095f:.063f)*attack-.04f*cast-.06f*hurt-.038f*guard;
  // Rotate around the waist and translate the upper body. The spear and
  // hovering seal follow the same transform as the hands.
  Vector2 Move(Vector2 point){
   var pivot=new Vector2(0,-648);
   return pivot+(point-pivot).Rotated(angle)+new Vector2(reach,lift);
  }
  if(warStar!=null){
   float glow=alpha*hand.Modulate.A;
   var hold=Move((grip-new Vector2(.45f*940,.917f*1673))*weaponScale);
   void Align(Node2D part){
    part.Visible=glow>.001f;
    part.Modulate=new Color(1,1,1,glow);
    part.Position=hold;
    part.Rotation=angle;
   }
   Align(blade!);Align(shaft!);
   warStar.Visible=glow>.001f;
   warStar.Modulate=new Color(1,1,1,glow);
   warStar.Position=Move(new Vector2(313,-1098+15*Sin(time*1.52f)-9*breath-35*cast-palmRise));
   warStar.Scale=Vector2.One*(1+.23f*cast+.12f*guard);
   if(warStar.Visible)warStar.QueueRedraw();
  }
  if(alpha<=0||ascended>=1)return;
  float w=form.Dimensions.X,h=form.Dimensions.Y;
  static float S(float a,float b,float x)=>Mathf.SmoothStep(a,b,x);
  form.Update(v=>{
   float x=v.X/w,y=v.Y/h;
   float chest=1-S(.24f,.62f,y);
   float anchor=war?.45f:.56f;
   var point=new Vector2((x-anchor)*w/h,y-(war?.917f:.997f))*(war?1444:1245);
   var motion=new Vector2((x-anchor)*10*breath+2*Sin(time*1.57f-.4f),-9*breath)*chest;
   float hair=war?S(.57f,.67f,x)*S(.30f,.38f,y)*(1-S(.44f,.49f,y)):(1-S(.15f,.425f,x))*S(.12f,.23f,y)*(1-S(.4f,.52f,y));
   float strand=war?S(.49f,.695f,x):S(.14f,.5f,y);
   float tip=hairWind.At(strand)*hair;
   motion+=war?new Vector2(12,23)*tip:new Vector2(22,9)*tip;
   float hem=war?S(.63f,.79f,x)*S(.37f,.62f,y):S(.34f,.77f,y)*(1-S(.86f,.96f,y))*(1-S(.12f,.41f,Abs(x-.54f))*.12f);
   float drape=war?S(.48f,.9f,x):S(.36f,.94f,y);
   motion+=new Vector2(war?13:22,war?31:8)*fabricWind.At(drape)*hem;
   if(!war){
    motion.X+=12*fabricWind.At(S(.22f,.64f,y))*S(.29f,.43f,Abs(x-.54f))*(1-S(.58f,.76f,y));
   }else{
    // Screen-left knee flexion and rear boot pivot around the grounded toe.
    float leg=S(.24f,.325f,x)*(1-S(.414f,.47f,x));
    float shin=S(.62f,.84f,y);
    point.X+=leg*(57*shin-21*S(.45f,.61f,y)*(1-shin));
    point.Y-=leg*shin*(10+Math.Clamp((x-.31f)*135,0,14));
    motion*=1-S(.72f,.79f,y)*S(.25f,.285f,x)*(1-S(.59f,.63f,x));
    // Keep the shaft rigid along the diagonal from the tip to the pommel.
    motion.X+=14*fabricWind.At(S(.42f,.81f,y))*(1-S(.22f,.31f,x))*S(.46f,.69f,y);
    motion*=S(.075f,.145f,Abs(x+.99f*y-.807f));
   }
   float weight=1-S(.41f,war?.81f:.96f,y);

   if(war){
    float arm=S(.26f,.47f,y)*(1-S(.50f,.61f,y))*(1-S(.30f,.41f,x));
    // Blend through the elbow and move the palm with the cube.
    motion.Y-=palmRise*S(.605f,.78f,x)*(1-S(.30f,.36f,y));
    weight=Math.Max(weight,arm);
   }else{
    // Raise the screen-right wrist, keeping the floating seal above the palm.
    float wrist=S(.63f,.82f,x)*(1-S(.24f,.52f,y));
    motion+=new Vector2(57,-79)*pointForward*wrist;
   }
   point+=motion;
   return point.Lerp(Move(point),weight);
  });
 }
}
