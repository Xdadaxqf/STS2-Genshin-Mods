using Godot;
namespace RaidenMod;

internal sealed partial class DreamRig {
    // Indices follow the three attachment points on the boss atlas.
    static readonly Vector2[] pivots = [new(1130,365),new(1028,98),new(89,600)];
    static Texture2D[]? layers;
    readonly Sprite2D[] hands = new Sprite2D[3];
    readonly Node2D burst = new(){Name="ThunderCut",ZIndex=9};
    int phase;
    static Texture2D[] SplitHands(){
        using var img=Art("Phase3").GetImage();
        img.Convert(Image.Format.Rgba8);
        int w=img.GetWidth(),h=img.GetHeight();
        var src=img.GetData();
        var result=new Texture2D[7];
        // Trace through transparent gaps. The sword gauntlet releases below its cuff.
        Vector2[][] outlines=[
            [new(845,414),new(1020,389),new(1062,375),new(1053,128),new(1230,128),new(1230,615),new(1150,620),new(1130,644),new(1100,644),new(1059,518),new(950,521),new(940,505),new(854,507)],
            [new(849,269),new(928,181),new(964,8),new(1110,8),new(1104,150),new(1014,308),new(925,364),new(850,352)],
            [new(0,450),new(74,450),new(96,491),new(112,508),new(139,522),new(168,526),new(167,660),new(287,899),new(535,1254),new(0,1254)],
            [new(308,447),new(375,443),new(394,465),new(474,456),new(533,459),new(580,454),new(596,455),new(602,464),new(590,487),new(567,489),new(532,494),new(507,496),new(483,504),new(411,502),new(321,530)],
            [new(0,0),new(592,0),new(568,194),new(535,264),new(533,354),new(447,451),new(309,445),new(258,530),new(0,575)],
            [new(858,661),new(887,642),new(915,637),new(941,650),new(950,674),new(950,699),new(979,739),new(1004,758),new(1007,724),new(1031,721),new(1045,711),new(1073,709),new(1100,701),new(1136,690),new(1160,630),new(1234,635),new(1225,836),new(1090,842),new(1070,841),new(1062,874),new(1020,908),new(934,893),new(912,807),new(892,721),new(862,701)]
        ];
        for(int i=0;i<=outlines.Length;i++){
            byte[] data=i==outlines.Length?src:new byte[src.Length];
            if(i<outlines.Length){
                var poly=outlines[i];
                var xs=new List<int>();
                for(int y=0;y<h;y++){
                    xs.Clear();
                    for(int k=0;k<poly.Length;k++){
                        var a=poly[k];var b=poly[(k+1)%poly.Length];
                        if((a.Y>y)!=(b.Y>y))xs.Add((int)Mathf.Lerp(a.X,b.X,(y-a.Y)/(b.Y-a.Y)));
                    }
                    xs.Sort();
                    for(int k=0;k<xs.Count;k+=2){
                        int p=4*(y*w+xs[k]),len=4*(xs[k+1]-xs[k]);
                        Array.Copy(src,p,data,p,len);Array.Clear(src,p,len);
                    }
                }
            }
            using var part=Image.CreateFromData(w,h,false,Image.Format.Rgba8,data);
            part.GenerateMipmaps();result[i]=ImageTexture.CreateFromImage(part);
        }
        return result;
    }
    readonly List<Line2D> rays=new();
    void Equip(){
        layers??=SplitHands();
        sprite.Texture=layers[4];sprite.Offset=new(0,-sprite.Texture.GetHeight()/2f);
        if(hands[0]!=null)return;
        for(int i=0;i<3;i++){
            var hand=hands[i]=new Sprite2D{Texture=layers[i],Centered=false,Offset=-pivots[i],Position=Home(i),Name="Hand"+i};
            sprite.AddChild(hand);
        }
        MountConductor();
        MountStorm();
        body.AddChild(burst);burst.Visible=false;
        var glow=new CanvasItemMaterial{BlendMode=CanvasItemMaterial.BlendModeEnum.Add};
        for(int i=0;i<42;i++){
            var l=new Line2D{Antialiased=true,Material=i==0?null:glow,JointMode=Line2D.LineJointMode.Round};
            if(i<5||i>=34){
                var taper=new Curve();taper.AddPoint(new(0,0));taper.AddPoint(new(.46f,1));taper.AddPoint(new(1,0));l.WidthCurve=taper;
            }
            rays.Add(l);burst.AddChild(l);
        }
    }
    Vector2 Home(int i)=>pivots[i]+sprite.Offset-sprite.Texture.GetSize()/2;
    static float Ease(float t)=>Mathf.SmoothStep(0,1,Math.Clamp(t,0,1));
    void Arc(Vector2 target,float t,bool blade,bool heavy,bool sweep,float stroke){
        float open=Ease((t-.34f)/.16f),fade=1-Ease((t-.54f)/.41f);
        burst.Visible=open*fade>0;
        if(!burst.Visible)return;
        burst.Position=target;
        burst.Rotation=sweep?-1.65f:blade?0:-1.25f;
        float size=(heavy?1.24f:1)*(blade?1:.57f);
        float half=236*size;
        var top=new Vector2(0,-half);
        var bottom=new Vector2(0,Mathf.Lerp(-half,half,open));
        for(int i=0;i<rays.Count;i++){
            var l=rays[i];
            if(i>=34){
                float tail=Ease((t-.54f)/.23f),front=stroke;
                l.Visible=blade&&tail<front;
                if(!l.Visible)continue;
                int band=i-34;
                float radius=(heavy?1.32f:1.13f)*(278-11*band);
                var points=new Vector2[25];
                for(int k=0;k<points.Length;k++){
                    float u=Mathf.Lerp(tail,front,k/24f);
                    var (grip,angle)=Cut(sweep,heavy,u);
                    points[k]=(grip+Vector2.Right.Rotated(angle+EdgeAxis)*radius).Rotated(-burst.Rotation);
                }
                l.Points=points;
                l.Width=band==0?4:band==1?10:26;
                l.DefaultColor=new Color(band==0?"fadcff":band==1?"c751ff":"7325ff",(1-tail)*(band<2?.93f:.48f-band*.05f));
                continue;
            }
            if(i<5){
                l.Width=(i switch{0=>78,1=>56,2=>30,3=>14,_=>5})*size*fade;
                l.DefaultColor=new Color(i switch{0=>"43048a",1=>"7108ff",2=>"a51aff",3=>"d460ff",_=>"fffaff"},open*fade*(i<2?.52f:1));
                l.Points=[top,top.Lerp(bottom,.16f),top.Lerp(bottom,.52f),top.Lerp(bottom,.87f),bottom];
            }else if(i<11){
                float side=i%2==0?1:-1;
                var pts=new Vector2[17];
                for(int k=0;k<17;k++){
                    float u=k/16f;
                    pts[k]=top.Lerp(bottom,u)+new Vector2(side*Mathf.Sin(u*Mathf.Pi)*(12+6*(i-5)+28*(1-fade)+16*Mathf.Sin(73*u+18*i*i+Mathf.Floor(t*23)+k*k*3.1f)),0);
                }
                l.Points=pts;l.Width=i<7?4:2;l.DefaultColor=new Color("b370ff",fade*open);
            }else if(i<34){
                float r=Ease((t-.435f)/.43f);
                var dir=Vector2.Right.Rotated(i*2.4f);
                float radius=(85+((i*47)%125))*size;
                l.Points=[dir*radius*r*r,dir*radius*r];
                l.Width=1+i%4;l.DefaultColor=new Color(i%3==0?"ffdfff":"a647ff",fade);
            }
        }
    }
    // Durations are seconds. Contact is a hard animation key even at low FPS.
    readonly record struct Beat(float Load,float Snap,float Stop,float Follow,float Recover){
        internal float Contact=>Load+Snap;
        internal float Total=>Contact+Stop+Follow+Recover;
    }
    static Beat Rhythm(int i,bool heavy,bool sweep)=>heavy?new(1.12f,.16f,.135f,.25f,.62f):
        sweep?new(.39f,.105f,.065f,.135f,.33f):i==2?new(.46f,.12f,.085f,.15f,.36f):
        i==0?new(.19f,.105f,.045f,.08f,.20f):new(.23f,.11f,.06f,.10f,.22f);

    static Vector2 Bend(Vector2 from,Vector2 control,Vector2 to,float u)
        =>from.Lerp(control,u).Lerp(control.Lerp(to,u),u);
    // Hand leads the swing. The blade stays cocked until the last part of the stroke.
    static (Vector2 grip,float angle) Cut(bool sweep,bool heavy,float u){
        var from=sweep?new Vector2(345,-117):new Vector2(257,-167);
        var elbow=sweep?new Vector2(277,19):new Vector2(46,-251);
        var hit=(sweep?new Vector2(150,-2):new Vector2(56,-142))*(heavy?1.16f:1);
        float cock=sweep?-.49f:heavy?2.82f:2.65f;
        float wrist=u*u*(.36f+.64f*u);
        return (Bend(from,elbow,hit,u*(.56f+.44f*u)),
            Mathf.Lerp(cock,sweep?1.95f:1.17f,wrist)+(sweep?-.09f:.09f)*Mathf.Sin(u*Mathf.Pi));
    }
    // Long axis from grip to tip. Roll about this axis without moving the tip.
    static readonly float EdgeAxis=new Vector2(416,644).Angle();
    void Pose(int i,Vector2 target,float seconds,bool heavy,bool sweep=false,bool rush=false){
        var hand=hands[i];
        var home=Home(i);
        if(rush||heavy)Advance(target,seconds,heavy);
        var idle=RestHand(i);
        var rest=body.ToLocal(sprite.ToGlobal(idle.Origin))-target;
        var beat=Rhythm(i,heavy,sweep);
        bool blade=i==2;
        float load=Math.Clamp(seconds/beat.Load,0,1);
        float stroke=Math.Clamp((seconds-beat.Load)/beat.Snap,0,1);
        float past=seconds-beat.Contact-beat.Stop;
        float follow=Math.Clamp(past/beat.Follow,0,1);
        float release=1-Mathf.Pow(1-follow,3);
        float back=Ease((past-beat.Follow)/beat.Recover);
        Vector2 grip;float angle;
        if(blade){
            var ready=Cut(sweep,heavy,0);
            var stage=sweep?new Vector2(241,-47):new Vector2(163,-117);
            if(load<1){
                // Lift clear, then draw back against the direction of attack.
                float lift=Ease(load/.59f),draw=Ease((load-.59f)/.41f);
                grip=Bend(rest,rest+new Vector2(-42,-116),stage,lift);
                grip=Bend(grip,stage+new Vector2(56,-11),ready.grip,draw);
                angle=Mathf.Lerp((sweep?.38f:1.72f)*Ease((load-.06f)/.54f),ready.angle,Ease((load-.60f)/.4f));
            }else (grip,angle)=Cut(sweep,heavy,stroke);
            grip+=(sweep?new Vector2(-83,-36):new Vector2(-34,93))*release;
            angle+=(sweep?.56f:-.54f)*release;
        }else{
            float draw=Ease(load);
            var pulled=rest+new Vector2(i==0?54:71,i==0?-35:40)*draw;
            var hit=i==0?new Vector2(74,0):new Vector2(15,-6);
            grip=Bend(pulled,pulled.Lerp(hit,.58f)+new Vector2(0,i==0?-138:97),hit,stroke*stroke);
            grip+=new Vector2(-42,i==0?18:-16)*release;
            angle=Mathf.Lerp((i==0?.46f:.62f)*draw,i==0?-1.57f:-2.16f,stroke*stroke);
        }
        grip=Bend(grip,rest+new Vector2(-65,blade?-132:81),rest,back);
        angle*=1-Ease((back-.10f)/.90f);
        float size=Ease(load)*(1-back);
        float scale=1+size*(heavy?.32f:.13f);
        var pos=sprite.ToLocal(body.ToGlobal(target+grip));
        var pose=new Transform2D(angle+idle.Rotation*(1-size),pos);
        if(blade&&!sweep){
            // The bright convex edge leads a rising sweep. Reverse the wrist for a downward cut.
            float roll=Ease((load-.19f)/.36f)*(1-Ease((back-.29f)/.56f));
            if(roll>0){
                float face=Mathf.Cos(Mathf.Pi*roll);
                if(Math.Abs(face)<.075f)face=face<0?-.075f:.075f;
                var axis=new Transform2D(EdgeAxis,Vector2.Zero);
                pose=pose*axis*new Transform2D(Vector2.Right,Vector2.Down*face,Vector2.Zero)*axis.Inverse();
            }
        }
        hand.Transform=pose.ScaledLocal(Vector2.One*scale);
        hand.ZIndex=seconds>0&&seconds<beat.Total?7:0;
        hand.Modulate=new Color(1+stroke*stroke*(1-back)*.65f,1,1+size);
        float fx=seconds<beat.Contact?.32f+.16f*stroke*stroke*stroke:
            .48f+.06f*Math.Clamp((seconds-beat.Contact)/beat.Stop,0,1)+.26f*follow+.2f*back;
        Conduct(i,seconds,beat,heavy,sweep);
        Arc(target,fx,blade,heavy,sweep,stroke);
        if(rush||heavy)Storm(target,seconds,heavy);
        if(seconds>=beat.Total){
            hand.Transform=idle;hand.Modulate=Colors.White;burst.Visible=false;
        }
    }
    static bool Sweep(string move,int j)=>j==2&&move is "A" or "C";
    internal static int HandFor(string move,int hit)=>move switch{
        "A"=>hit,"B"=>1,"C"=>hit switch{0=>1,1=>0,_=>2},_=>2
    };
    internal async Task Fly(string move,int hit,Vector2 globalTarget,Func<Task> damage){
        if(phase!=2||!GodotObject.IsInstanceValid(sprite)||!sprite.IsInsideTree()){await damage();return;}
        int i=HandFor(move,hit);
        var target=body.ToLocal(globalTarget);
        var tree=sprite.GetTree();
        bool heavy=move=="F";
        bool sweep=Sweep(move,hit);
        var beat=Rhythm(i,heavy,sweep);
        Task impact=Task.CompletedTask;
        bool landed=false;
        directing=true;
        if(heavy)ResetStorm();
        try{
            float t=0;
            while(GodotObject.IsInstanceValid(sprite)&&sprite.IsInsideTree()&&phase==2&&active!="Dead"){
                Pose(i,target,t,heavy,sweep,move=="D");
                if(!landed&&t>=beat.Contact){landed=true;impact=damage();}
                if(t>=beat.Total)break;
                await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                if(!GodotObject.IsInstanceValid(sprite))break;
                float next=t+Math.Min(.05f,(float)sprite.GetProcessDeltaTime());
                t=Math.Min(landed?beat.Total:beat.Contact,next);
            }
        }finally{
            directing=false;
            if(GodotObject.IsInstanceValid(group))ResetStorm();
            if(GodotObject.IsInstanceValid(hands[i])&&phase==2)Pose(i,target,beat.Total,heavy,sweep,move=="D");
        }
        if(!landed)await damage();
        else await impact;
    }
}







