using Godot;
namespace RaidenMod;

internal sealed partial class DreamRig {
    float breath;
    bool directing;
    Sprite2D socket=null!,empress=null!, palm=null!, upper=null!, forearm=null!, fingers=null!;
    Node2D spark=null!;
    readonly Vector2 waist=new(634,645);
    Vector2 Atlas(Vector2 p)=>p+sprite.Offset-sprite.Texture.GetSize()/2;
    void MountConductor(){
        Sprite2D Part(Node parent,string name,int sheet,Vector2 pivot,Vector2 origin,Rect2? area=null){
            var part=new Sprite2D{Name=name,Texture=layers![sheet],Centered=false,
                Offset=(area?.Position??Vector2.Zero)-pivot,Position=pivot-origin};
            if(area is {} region){part.RegionEnabled=true;part.RegionRect=region;part.RegionFilterClipEnabled=true;}
            parent.AddChild(part);return part;
        }
        socket=Part(sprite,"BladeSocket",4,new(317,249),new(627,1254));
        empress=Part(sprite,"Conductor",6,waist,new(627,1254));
        palm=Part(sprite,"OpenPalm",5,new(905,686),new(627,1254));
        Vector2 shoulder=new(587,474),elbow=new(488,482),wrist=new(396,487);
        upper=Part(empress,"Shoulder",3,shoulder,waist,new(475,440,132,85));
        forearm=Part(upper,"Elbow",3,elbow,shoulder,new(388,440,112,85));
        fingers=Part(forearm,"Wrist",3,wrist,elbow,new(305,440,101,85));
        // Cover the seam behind the white sleeve while the arm is lifted.
        empress.AddChild(new Line2D{Points=[new Vector2(580,453)-waist,new Vector2(580,488)-waist],
            Width=20,DefaultColor=new Color("483581"),ZIndex=-1});
        // Continue the occluded sash and braid behind the moving open palm.
        void Strand(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float width,string shade,float offset){
            var strip=new Line2D{Width=width,DefaultColor=new Color(shade),Antialiased=true,ZIndex=-1};
            for(int k=0;k<=18;k++){
                float u=k/18f;
                strip.AddPoint(a.BezierInterpolate(b,c,d,u)-waist+new Vector2(0,offset));
            }
            empress.AddChild(strip);
        }
        void Sash(float width,string shade,float dy)=>Strand(new(891,803),new(957,848),new(1034,836),new(1108,876),width,shade,dy);
        Sash(60,"653e96",0);Sash(54,"b285da",0);Sash(33,"e5c7f8",-9);Sash(6,"fcecff",-17);
        void Braid(float width,string shade,float dy)=>Strand(new(829,671),new(881,697),new(942,711),new(992,693),width,shade,dy);
        Braid(45,"201742",0);Braid(38,"443583",0);Braid(11,"6652ae",-9);
        spark=new Node2D{Name="Command",Position=new(-68,-12),ZIndex=5};
        fingers.AddChild(spark);
        var mat=new CanvasItemMaterial{BlendMode=CanvasItemMaterial.BlendModeEnum.Add};
        for(int j=0;j<3;j++){
            var line=new Line2D{Width=j==0?5:2.6f,Antialiased=true,Material=mat,
                DefaultColor=new Color(j==0?"8b42ff":"ffe4ff")};
            for(int k=0;k<=32;k++){
                float a=Mathf.Tau*k/32;
                float radius=j==0?23:j==1?13:5+28*Mathf.Pow(Mathf.Abs(Mathf.Cos(a*2)),12);
                line.AddPoint(Vector2.Right.Rotated(a)*radius);
            }
            spark.AddChild(line);
        }
    }
    Transform2D RestHand(int i){
        float w=breath*1.8f+i*2.1f;
        float a=Mathf.Sin(w)*(i==2?.029f:.068f);
        var p=Home(i);
        if(i==2){
            var cuff=Atlas(new(117,512));
            return new Transform2D(a,cuff+(p-cuff).Rotated(a));
        }
        return new Transform2D(a,p+new Vector2(7*Mathf.Cos(w),15*Mathf.Sin(w)));
    }
    void Conduct(int activeHand,float t,Beat beat,bool heavy,bool sweep){
        float w=breath*1.9f;
        bool blade=activeHand==2;
        float strength=heavy?1.16f:blade?1:.7f;
        float recover=Ease((t-beat.Contact-beat.Stop-beat.Follow)/beat.Recover);
        float end=1-recover;
        float Cue(float delay)=>Ease((t-beat.Load+delay)/(beat.Snap+.026f));
        float load=Ease(t/(beat.Load*.84f))*end;
        float push=Cue(.082f)*end;
        float recoil=Ease((t-beat.Contact-beat.Stop)/beat.Follow)*end;
        float wind=(load-push)*strength;
        float drive=(push+.18f*recoil)*strength;
        // Shift the centre of mass before the shoulder turns, then uncurl the elbow and wrist.
        empress.Position=Atlas(waist)+new Vector2(5*Mathf.Sin(w*.8f)+27*wind-43*drive,
            8*Mathf.Sin(w)-27*wind+(sweep?-7:27)*drive);
        empress.Rotation=.018f*Mathf.Sin(w+.6f)+.084f*wind-.109f*drive;
        float shoulder=Cue(.071f)*end,elbow=Cue(.047f)*end,wrist=Cue(.026f)*end;
        float lift=sweep?-.33f:blade?.52f:activeHand==0?-.24f:.38f;
        float extension=sweep?.32f:blade?-.37f:activeHand==0?.16f:-.12f;
        upper.Rotation=.052f*Mathf.Sin(w+.35f)+strength*(lift*(load-shoulder)+extension*shoulder);
        forearm.Rotation=.07f*Mathf.Sin(w-.32f)+strength*((sweep?-.84f:blade?.65f:.86f)*(load-elbow)
            +(sweep?.17f:blade?-.22f:.04f)*elbow+(sweep?.10f:-.13f)*recoil);
        fingers.Rotation=.08f*Mathf.Sin(w-.9f)+(sweep?-.39f:.48f)*(load-wrist)
            +(sweep?.26f:-.28f)*wrist;
        float power=Math.Max(0,load-.72f*recoil);
        spark.Visible=power>.01f;
        spark.Rotation=breath*2.3f+t*4;
        spark.Scale=Vector2.One*power*(heavy?1.55f:1);
        spark.Modulate=new Color(1,1,1,power);
        float wave=Ease((t-beat.Load+.012f)/(beat.Snap+.08f))*end;
        palm.Position=Atlas(new(905,686))+new Vector2(9*Mathf.Sin(w+.7f)+28*wind,
            13*Mathf.Cos(w)+22*wind+32*wave);
        palm.Rotation=.055f*Mathf.Cos(w-.8f)-.064f*wind+.17f*wave;
        // The blade mount counters the launch while the sword is away.
        float detach=blade?Ease(t/(beat.Load*.65f))*end:0;
        socket.Position=Atlas(new(317,249))+new Vector2(-42*wind-15*wave,-18*wind+17*wave)*detach;
        socket.Rotation=detach*(-.14f*wind+.105f*wave);
        for(int k=0;k<3;k++){
            if(k==activeHand)continue;
            var idle=RestHand(k);
            float echo=Ease((t-beat.Load-.035f*k)/(beat.Snap+.095f))*end;
            float bend=(load-echo*1.64f)*strength;
            float turn=bend*(k==0?-.22f:k==1?.19f:.135f);
            if(k==2){
                var cuff=Atlas(new(117,512));
                hands[k].Transform=new Transform2D(idle.Rotation+turn,cuff+(idle.Origin-cuff).Rotated(turn));
            }else{
                var fan=new Vector2(42*wind,(k==0?9:-31)*bend);
                hands[k].Transform=new Transform2D(idle.Rotation+turn,idle.Origin+fan);
            }
        }
    }
}

