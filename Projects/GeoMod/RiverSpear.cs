using Godot;
using static System.MathF;
namespace GeoMod;
internal sealed partial class GoldRig
{
    // Tip coordinates in the six drawings. Only the residual wake is procedural.
    static readonly Vector2[] FrontTip = [new(172,6),new(523,245),new(967,252),new(15,757),new(487,977)];
    static readonly Vector2[] RearTip = [new(174,481),new(934,55),new(1493,251),new(493,585),new(993,794)];
    static Vector2 LanceEnd(int pose,bool rear)
    {
        var key=frames["lance"][pose];
        return ((rear?RearTip:FrontTip)[pose]-new Vector2(key.pivot,key.foot))*key.scale;
    }
    void PaintRiver(EnemyScore move,float t)
    {
        if(sheet!="lance"||frameId<0||frameId>=FrontTip.Length)return;
        bool thrust=move.Id=="FLASH";
        float fade=Smooth(0,.11f,t)*(1-Smooth(move.Last+.06f,move.Last+.31f,t));
        for(int side=0;side<2;side++){
            bool rear=side==1;
            float a=fade*(rear?.50f:1);
            if(a<=0)continue;
            Vector2 Trail(float age){
                float sample=Max(0,t-age);
                int pose=move.Frame(sample);
                if(pose<0||pose>4)pose=frameId;
                Vector2 point=LanceEnd(pose,rear);
                // Carry the tip around the grip between successive hand drawings.
                for(int j=0;j<move.Hits+(thrust?1:0);j++){
                    float end=thrust?(j==0?move.Strike*.52f:move.Strike-.042f):move.Strike+j*move.Beat-(j==0?.042f:.035f);
                    const float transition=.104f;
                    if(sample<end-transition||sample>=end)continue;
                    int next=move.Frame(end+.002f);
                    float f=Ease((sample-end+transition)/transition);
                    float bend=(rear?-1:1)*(thrust?44:94)*(j%2==0?1:-1);
                    point=point.Lerp(LanceEnd(next,rear),f)+new Vector2(-bend,.32f*bend)*Sin(f*PI);
                }
                return Travel(sample)+point.Rotated(body.Rotation);
            }
            float life=thrust?.105f:.153f;
            var tip=Trail(0);
            float force=Clamp01(tip.DistanceTo(Trail(.072f))/96);
            Glow(tip,17+force*12,Aqua,a*.51f);
            if(force<.025f)continue;
            int count=Lite?11:24;
            var prior=tip;var lastFoam=tip;
            for(int i=1;i<=count;i++){
                float u=i/(float)count;
                var p=Trail(life*u);
                var v=(p-prior).Normalized().Orthogonal();
                float wave=Sin(u*9-clock*19)*4+Sin(u*18+clock*7)*2;
                var foam=p+v*(wave+7)*Sin(u*PI);
                float strength=a*force*(1-u);
                float width=(1-u)*(2+6*Sin(u*PI));
                if(width>.06f){
                    sparks.DrawLine(prior,p,Tint(new Color("098bef"),.44f*strength),width*2.6f,true);
                    sparks.DrawLine(prior,p,Tint(Aqua,.92f*strength),width,true);
                    sparks.DrawLine(prior,p,Tint(new Color("e3ffff"),strength),Max(1,width*.28f),true);
                    if(!Lite)sparks.DrawLine(lastFoam,foam,Tint(new Color("71ebff"),strength*.85f),1.55f,true);
                }
                prior=p;lastFoam=foam;
            }
            for(int j=0;j<(Lite?6:17);j++){
                float u=(clock*3.8f+j*.618034f)%1;
                float d=life*u;
                var v=(Trail(d)-Trail(d+.005f)).Normalized();
                var p=Trail(d)+v.Orthogonal()*(u*Sin(j*47.3f)*41)+Vector2.Down*(39*u*u);
                float r=1.1f+2*Abs(Sin(23.7f*j));
                float opacity=force*a*Sin(u*PI);
                sparks.DrawLine(p-v*5,p,Tint(Aqua,.78f*opacity),r,true);
                sparks.DrawCircle(p,r,Tint(new Color("c1fcff"),opacity));
            }
        }
        for(int j=0;j<move.Hits;j++){
            float age=(t-move.Strike-j*move.Beat)/.245f;
            if(age<=0||age>=1)continue;
            int pose=move.Frame(move.Strike+j*move.Beat);
            var contact=destination+LanceEnd(pose,false).Rotated(body.Rotation);
            for(int k=0;k<(Lite?8:18);k++){
                var n=Unit(k*2.4f);
                float r=(1-(1-age)*(1-age))*(36+71*Abs(Sin(k*11.12f)));
                var point=contact+n*r+Vector2.Down*(age*age*54);
                sparks.DrawLine(point-n*(12*(1-age)),point,Tint(Aqua,.8f*(1-age)),3,true);
                sparks.DrawCircle(point,2.5f,Tint(Colors.White,1-age));
            }
            Star(contact,19*(1-age),1-age,Gleam(Aqua),.2f);
        }
    }
}
