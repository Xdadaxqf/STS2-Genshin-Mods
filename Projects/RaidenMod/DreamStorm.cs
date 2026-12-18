using Godot;
namespace RaidenMod;

internal sealed partial class DreamRig {
    // Only the visual group travels. The creature, intent and target anchors stay in place.
    readonly Node2D group=new(){Name="Formation",ZIndex=2};
    readonly List<Line2D> iris=new();
    Node2D halo=null!,eye=null!,strike=null!,wake=null!;
    readonly List<Line2D> beams=new();
    float chargeStart,breakStart,breakLevel;
    bool charging,broken;
    const float Cycle=Mathf.Tau*20;
    float Since(float start)=>Mathf.PosMod(breath-start,Cycle);
    static Vector2[] CurvePoints(int n,Func<float,Vector2> sample){
        var pts=new Vector2[n+1];
        for(int k=0;k<=n;k++)pts[k]=sample(k/(float)n);
        return pts;
    }
    static Vector2[] Orbit(float r,float start=0,float extent=Mathf.Tau,float aspect=1)
        =>CurvePoints(64,u=>Vector2.Right.Rotated(start+extent*u)*new Vector2(r,r*aspect));
    void MountStorm(){
        Node2D Layer(string name,int depth){
            var node=new Node2D{Name=name,ZIndex=depth,Visible=false};body.AddChild(node);return node;
        }
        halo=Layer("Seal",0);eye=Layer("StormEye",6);strike=Layer("Skyfall",8);wake=Layer("Slipstream",1);
        var add=new CanvasItemMaterial{BlendMode=CanvasItemMaterial.BlendModeEnum.Add};
        Line2D Line(Node2D parent,float width,string color,Vector2[] pts){
            var l=new Line2D{Material=add,Width=width,DefaultColor=new Color(color),Points=pts,
                Antialiased=true,JointMode=Line2D.LineJointMode.Round};
            parent.AddChild(l);return l;
        }
        Line(halo,12,"5721d455",Orbit(215));Line(halo,2,"dd99ff",Orbit(215));
        Line(halo,1.4f,"9651ff",Orbit(198));
        for(int j=0;j<12;j++){
            float a=j*Mathf.Tau/12;
            Line(halo,3,"a879ff",Orbit(207,a+.065f,.39f));
            Vector2 P(float x,float y)=>new Vector2(x,y).Rotated(a);
            float tip=j%3==0?254:228;
            Line(halo,2,"edbaff",[P(187,0),P(208,7),P(tip,0),P(208,-7),P(187,0)]);
        }
        var lid=CurvePoints(96,u=>{
            float a=Mathf.Tau*u;
            return new Vector2(185*Mathf.Cos(a),52*Mathf.Sin(a)*Mathf.Abs(Mathf.Sin(a)));
        });
        eye.AddChild(new Polygon2D{Polygon=lid,Color=new Color("210837ee")});
        Line(eye,16,"6622d488",lid);Line(eye,3,"ecbaff",lid);
        Line(eye,4,"ad41ff",Orbit(46));Line(eye,1.5f,"d8beff",Orbit(39));
        Line(eye,11,"c861ff",Orbit(10));Line(eye,10,"fff8ff",Orbit(5));
        for(int j=0;j<3;j++){
            float a=j*Mathf.Tau/3;
            var arc=Line(eye,13,"f7d6ff",CurvePoints(30,u=>Vector2.Right.Rotated(a+1.94f*u)*(20+16*u)));
            iris.Add(arc);
            var taper=new Curve();taper.AddPoint(new(0,.93f));taper.AddPoint(new(.24f,1));taper.AddPoint(new(1,0));arc.WidthCurve=taper;
        }
        for(int j=0;j<40;j++){
            var l=Line(j<30?strike:wake,1,"ffffff",[]);
            if(j<4||j>=30){
                var taper=new Curve();taper.AddPoint(new(0,.08f));taper.AddPoint(new(.38f,1));taper.AddPoint(new(1,0));l.WidthCurve=taper;
                if(j>=30)taper.SetPointValue(0,1);
            }
            beams.Add(l);
        }
    }
    internal void ResetStorm(){
        charging=broken=false;group.Position=Vector2.Zero;
        if(halo!=null)halo.Visible=eye.Visible=strike.Visible=wake.Visible=false;
    }
    internal void Gather(){
        if(phase!=2||active=="Dead")return;
        charging=true;broken=false;chargeStart=breath;
    }
    internal void Disrupt(){
        if(!charging)return;
        breakLevel=Ease(Since(chargeStart)/.55f);
        charging=false;broken=true;breakStart=breath;
    }
    void Seal(float amount,float scale,float angle){
        halo.Visible=amount>.001f;
        halo.Position=group.Position+new Vector2(0,-226);
        halo.Rotation=angle;halo.Scale=Vector2.One*scale;
        halo.Modulate=new Color(1,1,1,amount);
    }
    void RestPose(){
        Conduct(-1,0,Rhythm(0,false,false),false,false);
        if(!charging&&!broken)return;
        float snap=broken?Ease(Since(breakStart)/.46f):0;
        float power=broken?breakLevel*(1-snap):Ease(Since(chargeStart)/.55f);
        float recoil=Mathf.Sin(Mathf.Pi*snap);
        group.Position=new Vector2(29*recoil,-21*power+15*recoil);
        upper.Rotation+=.34f*power-.5f*recoil;
        forearm.Rotation+=.45f*power;
        palm.Rotation-=.21f*power;
        empress.Rotation+=.075f*power+.12f*recoil;
        Seal(power*(.77f+.14f*Mathf.Cos(breath*4)),.68f+.32f*power+.57f*recoil,breath*.7f+snap);
        if(snap>=1)ResetStorm();
    }
    void Advance(Vector2 target,float t,bool heavy){
        var beat=Rhythm(2,heavy,false);
        float rear=Ease(t/(beat.Load*.86f));
        float dash=Ease((t-beat.Load+.09f)/(beat.Snap+.09f));
        float thru=Ease((t-beat.Contact-beat.Stop)/beat.Follow);
        float retreat=Ease((t-beat.Contact-beat.Stop-beat.Follow)/beat.Recover);
        var wind=heavy?new Vector2(6,-91):new Vector2(46,-42);
        var hit=new Vector2(Math.Min(-45,target.X+(heavy?315:238)),Math.Clamp(target.Y+171,-62,36));
        var p=(wind*rear).Lerp(hit,dash)+new Vector2(-28,9)*thru;
        p.Y-=Mathf.Sin(dash*Mathf.Pi)*(heavy?25:43);
        group.Position=Bend(p,new Vector2(p.X*.56f,-100),Vector2.Zero,retreat);
        if(heavy)group.Position+=new Vector2(0,-21)*(1-Ease(t/.37f));
    }
    void Storm(Vector2 target,float t,bool heavy){
        var beat=Rhythm(2,heavy,false);
        float impact=t-beat.Contact;
        if(t>=beat.Total){ResetStorm();return;}
        float trail=Ease((impact+.27f)/.19f)*(1-Ease(impact/.32f));
        wake.Visible=trail>0;
        for(int j=30;j<40&&trail>0;j++){
            var l=beams[j];float y=-390+(j-30)*36;
            var p=group.Position+new Vector2(48+j%3*19,y);
            l.Points=[p,p+new Vector2((132+j%4*55)*trail,-18)];
            l.Width=j%3==0?4:1.7f;l.DefaultColor=new Color("ad6aff",trail*.72f);
        }
        if(!heavy)return;
        float open=Ease((t-.12f)/.52f),close=Ease((impact-.04f)/.44f);
        float rise=Ease(t/.42f)*(1-Ease((t-.58f)/.43f));
        // Maintain continuity from the telegraph through the first lift.

        upper.Rotation+=.34f*(1-Ease(t/.41f));
        forearm.Rotation+=.45f*(1-Ease(t/.41f));
        palm.Rotation-=.21f*(1-Ease(t/.41f));
        empress.Rotation+=.075f*(1-Ease(t/.41f));
        Seal((.8f+.18f*rise)*(1-close),1+.15f*rise+.34f*close,breath*.7f+t*t*2.8f);
        eye.Visible=open>0&&close<1;
        foreach(var comma in iris)comma.Rotation=-2.8f*open-2*close;
        eye.Position=target+new Vector2(0,-285);
        eye.Scale=new Vector2(.28f+.72f*open+.33f*close,.02f+open*(1-close));
        eye.Modulate=new Color(1,1,1,1-close);
        strike.Position=target;
        float fall=Ease((impact+.14f)/.14f);
        float fade=1-Ease((impact-.09f)/.51f);
        strike.Visible=fall*fade>0;
        if(!strike.Visible)return;
        for(int j=0;j<30;j++){
            var l=beams[j];
            if(j<4){
                l.Width=(j switch{0=>126,1=>70,2=>31,_=>7})*fade;
                l.DefaultColor=new Color(j switch{0=>"4814ac",1=>"792bff",2=>"cf82ff",_=>"ffffff"},fade*(j==0?.48f:.81f));
                l.Points=[new(0,-283),new(0,-283+115*fall),new(0,-283+377*fall),new(0,-283+451*fall)];
            }else if(j<12){
                float x=(j%2==0?1:-1)*(34+j*8);
                l.Points=CurvePoints(22,u=>new Vector2(x*Mathf.Sin(Mathf.Pi*u)+
                    18*Mathf.Sin((287+12*j)*u*u+17.5f*j+Mathf.Floor(t*25))*Mathf.Sin(Mathf.Pi*u),-281+448*fall*u));
                l.Width=j%3==0?4:2;l.DefaultColor=new Color("bd8bff",fade);
            }else{
                float spread=Ease(impact/.59f);
                float a=j*2.4f;
                var dir=Vector2.Right.Rotated(a)*new Vector2(1,.33f);
                var start=new Vector2(0,145);
                float length=(190+j%4*41)*spread;
                l.Points=[start+dir*length*.34f,start+dir*length*.55f+new Vector2(10,-15),start+dir*length];
                l.Width=2+j%3;l.DefaultColor=new Color("bc6eff",fade*fall);
            }
        }
    }
}

