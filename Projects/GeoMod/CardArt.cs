using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class GeoStage{
 readonly int hits=1;
 readonly bool plus;
 static Vector2 Unit(float r)=>Vector2.Right.Rotated(r);
 void PlayArt(float u){
  float a=Sin(PI*u),ease=Out(u);
  Vector2 hub=V(0,-164),palm=V(91,-244);
  var warm=new Color("ba5222");var jade=new Color("68c3ad");
  void Glyph(Vector2 pt,float r,float angle,int corners,float alpha){
   for(int j=0;j<corners;j++){
    var v=Unit(angle+j*Mathf.Tau/corners);
    Beam(pt+r*v,pt+r*v.Rotated(Mathf.Tau/corners),1.45f,alpha);
   }
  }
  if(plus&&!lite)for(int j=0;j<3;j++)Diamond(palm+Unit(2.1f*j+u)*(19+34*u),3,a);
  switch(kind){
   case "socket":case "rise":{
    for(int j=-1;j<=1;j++){
     Vector2 foot=V(j*84,6-15*Abs(j));
     float width=25+8*ease;
     Vector2 x=V(width,0),y=V(0,width*.42f);
     Beam(foot-x,foot-y,2,a);Beam(foot-y,foot+x,2,a);
     Beam(foot+x,foot+y,2,a);Beam(foot+y,foot-x,2,a);
     if(kind=="rise"){
      for(int m=-1;m<=1;m++){
       var start=foot+m*x*.67f;
       Beam(start,start-V(0,(160-55*Abs(m))*ease),2,a);
      }
     }else Diamond(foot-V(0,31+17*ease),10,a);
    }break;}
   case "spike":case "peaks":case "fissure":case "aftershock":case "avalanche":case "collapse":{
    bool down=kind=="avalanche",minor=kind is "fissure" or "aftershock";
    Vector2 point=kind=="collapse"?V(-115,-22):goal+V(0,52);
    int count=kind=="peaks"?6:minor?4:3;
    for(int i=0;i<count;i++){
     float s=Sat((u-i*.045f)*1.34f),b=Sin(PI*s);
     if(b<.01f)continue;
     var pos=point+V((i-(count-1)*.5f)*31,down?-255*(1-Out(s)):0);
     Vector2 left=pos-V(16,0),right=pos+V(14,0),tip=pos+V((i-count*.5f)*12,-(minor?46:147)*(1-.23f*(i%3))*Out(s));
     Fill(Fade(Stone,b),left,tip,right);Fill(Fade(warm,.9f*b),pos,tip,right);Beam(left,tip,2,b);
    }
    Wave(point,u,minor?110:174);
    if(!minor)Debris(point,u,110);break;}
   case "ridge":
    for(int i=0;i<(plus?3:2);i++){
     float k=Sat((u-i*.10f)*1.27f);
     if(k>0&&k<1)Pillar(V(i==0?-140:i==1?145:-207,0),k);
    }break;
   case "hammer":case "splinter":case "nova":case "comet":case "shower":case "lightning":{
    int count=kind=="shower"?4:1;
    for(int i=0;i<count;i++){
     float k=Sat((u-i*.106f)*1.48f);
     if(k<=0||k>=1)continue;
     var land=goal+V((i-(count-1)*.5f)*28,0);
     float s=Sat(k*2.2f);
     var approach=kind=="splinter"?palm:land+V(kind=="hammer"?-18:-118,-255);
     var now=approach.Lerp(land,s*s);
     if(kind=="lightning"){
      var mid=land+V(-33,-113);
      Beam(approach,mid,4,a);Beam(mid,mid+V(56,-16),4,a);Beam(mid+V(56,-16),land,4,a);
     }else if(kind=="nova")Glyph(land,84*(1-k),k,6,a);
     else if(s<1){
      Beam(now,now.Lerp(approach,.38f),4,Sin(k*PI));
      if(kind=="hammer")PalmSeal.Draw(Layer,now,34,k,.5f);else Diamond(now,count==1?18:9,1);
     }
     if(k>.44f){float f=(k-.44f)/.56f;Glow(land,93,1-f);Debris(land,f,count==1?104:48);Wave(land,f,98);}
    }break;}
   case "guard":case "plates":case "mirror":case "bastion":case "thorns":case "mend":{
    int count=kind=="bastion"?7:kind=="mirror"?4:kind=="guard"?2:6;
    for(int i=0;i<count;i++){
     float theta=(i+.5f)*Mathf.Tau/count;
     Vector2 pos=hub+V(103*Sin(theta),110*Cos(theta));
     if(kind=="mend"){
      Diamond(pos.Lerp(hub,ease),9,a);continue;
     }
     if(kind=="thorns"){
      var dir=(pos-hub).Normalized();var side=dir.Orthogonal()*12;
      Fill(Fade(Sun,a),pos-side,pos+dir*65*ease,pos+side);continue;
     }
     pos+=V(0,52*(1-ease));
     var y=V(0,count==2?71:42);var x=V(22,0);
     Fill(Fade(jade,.28f*a),pos-y,pos+x,pos+y,pos-x);
     Beam(pos-y,pos+x,2,a);Beam(pos+x,pos+y,2,a);
     Diamond(pos,kind=="mirror"?17:9,a);
    }break;}
   case "petrify":case "brand":{
    var pos=goal+V(0,-18*(1-ease));
    Glyph(pos,70-26*ease,PI*.25f,4,a);Glyph(pos,50-24*ease,PI*.25f,4,a);
    if(kind=="petrify"){
     for(int i=-1;i<=1;i++){
      var q=pos+V(i*22,48);
      Fill(Fade(new("af9074"),.78f*a),q-V(14,0),q+V(0,-98+22*Abs(i)),q+V(14,0));
     }
    }else Diamond(pos,18,a);
    break;}
   case "scroll":case "seal":case "debt":case "kept":case "broken":case "coins":case "draw":{
    Vector2 p=V(101,-160-53*ease);
    if(kind=="coins"||kind=="draw"){
     for(int i=-1;i<=1;i++){
      var q=p+V(i*40*ease,15*Abs(i)-33*u);
      if(kind=="coins"){
       Layer.DrawCircle(q,15,Fade(Sun,a));Glyph(q,11,PI*.25f,4,a);Fill(Fade(Ink,a),q-V(4,4),q+V(4,-4),q+V(4,4),q+V(-4,4));
      }else{
       Vector2 x=V(13,0).Rotated(i*.3f),y=x.Orthogonal()*1.5f;
       Fill(Fade(Stone,a),q-x-y,q+x-y,q+x+y,q-x+y);
       Beam(q-x-y,q-x+y,1.4f,a);Diamond(q,7,a);
      }
     }
    }else if(kind=="scroll"){
     var x=V(57*ease,0);var y=V(0,33);
     Fill(Fade(new("eed59d"),a),p-x-y,p+x-y,p+x+y,p-x+y);
     foreach(int k in new[]{-1,1})Beam(p+x*k-y*1.2f,p+x*k+y*1.2f,4,a);
     for(int j=-2;j<=2;j++)Layer.DrawLine(p+V(j*12*ease,-20),p+V(j*12*ease,15-4*j),Fade(Ink,a),3);
    }else{
     var col=kind=="kept"?jade:kind=="seal"?Sun:new Color("f15932");
     var x=V(21+32*(1-ease),0).Rotated(-.13f);var y=x.Orthogonal();
     Fill(Fade(col,.84f*a),p-x-y,p+x-y,p+x+y,p-x+y);
     Diamond(p,14,a);
     if(kind=="broken")Debris(p,u,97);
     if(kind=="kept")Beam(p-x,p+y,2,a);
    }break;}
   case "strike":case "lances":case "flock":case "thrust":case "return":case "barrage":case "cross":case "sky":case "rush":case "sweep":case "split":case "uppercut":{
    int n=Math.Clamp(hits,1,32);
    for(int i=0;i<n;i++){
     float f=n==1?u:(u-i*.75f/(n-1))*4;
     if(f<=0||f>=1)continue;
     float theta=kind switch{"uppercut"=>-1.19f,"sky"=>-.85f+i%2*.36f,"return"=>2.93f,"flock"=>Mathf.Tau*i/n,"barrage"=>1.14f+.13f*(i%3),"thrust"=>-.06f,"sweep"=>.5f,"split"=>-.74f,"strike"=>-.4f,_=>i%2==0?-.37f:.4f};
     var v=Unit(theta);var pos=goal+v.Orthogonal()*((i%3-1)*11);
     var tip=pos+v*(242*Out(f)-116);
     Slash(tip,v,Sin(PI*f));
     if(f>.19f){Glow(pos,54,1-f);Diamond(pos,12,1-f);}
    }break;}
   case "ascent":case "charge":case "gather":case "veins":case "fuel":case "stance":{
    int n=kind=="stance"?4:7;
    for(int i=0;i<n;i++){
     float theta=i*Mathf.Tau/n;
     var start=V(118*Cos(theta),-16+27*Sin(theta));
     var finish=kind=="fuel"||kind=="charge"||kind=="gather"?palm:start+V(27*Sin(theta),-224);
     var pt=start.Lerp(finish,ease);
     var v=kind=="stance"?V(23,-68):V(8,-23);
     Beam(pt-v,pt,kind=="stance"?3:1.4f,a);
     Diamond(pt,kind=="gather"?9:6,a);
    }break;}
   case "stars":case "sun":case "canopy":case "dial":case "crest":case "choice":case "implosion":{
    Vector2 pt=kind=="implosion"?goal:kind is "choice" or "sun"?palm:hub;
    float r=kind=="implosion"?132*(1-u):kind=="choice"?35:kind=="sun"?55:134;
    Glow(pt,r,a*.6f);
    for(int i=0;i<8;i++){
     float angle=i*PI/4+u*.72f;var q=pt+Unit(angle)*r;
     if(kind=="canopy"&&q.Y>pt.Y)continue;
     Diamond(q,kind=="stars"?5+i%3:7,a);
     if(kind=="dial"||kind=="crest")Beam(q,q+Unit(angle)*16,2,a);
     if(kind=="stars"&&i%3!=0)Beam(q,pt+Unit(angle-PI/4)*r,1,a*.6f);
    }
    if(kind!="stars"&&kind!="canopy")Glyph(pt,r,u*.72f,8,.72f*a);
    if(kind=="sun")PalmSeal.Draw(Layer,pt,33*a,u*3,a);
    break;}
   default:throw new InvalidOperationException("Unknown GeoMod effect "+kind);
  }
 }
}


