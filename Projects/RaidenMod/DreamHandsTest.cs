#if DREAM_TEST
using Godot;
namespace RaidenMod;
internal sealed partial class DreamRig{
 internal static async Task CheckHands(SceneTree tree,string? path){
    var r=new DreamRig();
    r.root.RemoveChild(r.body);
    var view=new SubViewport{Size=new(1200,840),RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
    tree.Root.AddChild(view);
    view.AddChild(new ColorRect{Size=new(1200,840),Color=new Color("15122a")});
    view.AddChild(new Line2D{Points=[new(0,644),new(1200,644)],Width=2,DefaultColor=new Color("473760")});
    var point=new Vector2(358,474);
    for(int k=0;k<3;k++){
        var ring=new Line2D{Width=2,DefaultColor=new Color("9482c0")};
        for(int n=0;n<=64;n++)ring.AddPoint(point+Vector2.Right.Rotated(Mathf.Tau*n/64)*(5+k*24));
        view.AddChild(ring);
    }
    view.AddChild(r.body);r.body.Position=new(904,644);r.SetPhase(2);
    int frame=0;
    async Task Capture(){
        if(!string.IsNullOrEmpty(path)){
            await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=view.GetTexture().GetImage();
            if(image.SavePng(path+"/"+frame.ToString("D4")+".png")!=Error.Ok)throw new Exception("render");
        }
        frame++;
    }
    async Task Idle(int n){
        for(int k=0;k<n;k++){
            r.breath=frame/60f;
            r.sprite.Position=Vector2.Up*(4.5f-4.5f*Mathf.Cos(r.breath*1.904f));
            r.RestPose();
            await Capture();
        }
    }
    await Idle(24);
    foreach(var (move,j) in new[]{("A",0),("A",1),("A",2),("D",0),("F",0)}){
        if(move=="F"){
            GD.Print("[Dream] charge frame ",frame);
            r.Gather();await Idle(55);
            if(!r.halo.Visible)throw new Exception("charge");
            r.ResetStorm();
        }
        int i=HandFor(move,j);var h=r.hands[i];
        var start=h.Position;
        if(h.Centered||h.Offset!=-pivots[i]||!start.IsEqualApprox(r.RestHand(i).Origin))throw new Exception("anchor");
        bool heavy=move=="F",sweep=Sweep(move,j);
        var beat=Rhythm(i,heavy,sweep);
        int count=(int)Math.Ceiling(beat.Total*60);
        void Sample(float at)=>r.Pose(i,point-r.body.Position,at,heavy,sweep,move=="D");
        Sample(beat.Contact);
        var lockPose=h.GlobalTransform;
        if((move=="D"||heavy)&&r.group.Position.X> -190)throw new Exception("dash");
        if(heavy&&(!r.eye.Visible||!r.strike.Visible))throw new Exception("skyfall");
        if(i==2){
            // Compare the actual bright edge with the spine at the middle of the blade.
            var edge=new Vector2(125,350);
            var normal=lockPose.BasisXform(new Vector2(-40,20));
            Sample(beat.Contact-.018f);
            var travel=lockPose*edge-h.GlobalTransform*edge;
            float leading=travel.Normalized().Dot(normal.Normalized());
            GD.Print("[Dream] edge ",move," alignment ",leading);
            if(leading<.45f)throw new Exception("spine first");
        }
        Sample(beat.Contact+beat.Stop*.95f);
        if(!lockPose.IsEqualApprox(h.GlobalTransform))throw new Exception("hit slide");
        Sample(beat.Contact+beat.Stop+beat.Follow*.55f);
        if(h.GlobalPosition.DistanceTo(lockPose.Origin)<25)throw new Exception("no follow");
        if(i==2){
            Sample(beat.Load*.59f);var prep=h.GlobalPosition;
            Sample(beat.Load);var wind=h.GlobalPosition;
            if(wind.X-prep.X<72||wind.Y>=prep.Y)throw new Exception("wind");
            float slow=wind.DistanceTo(prep)/(.41f*beat.Load);
            float fast=wind.DistanceTo(lockPose.Origin)/beat.Snap;
            if(fast<slow*1.8f)throw new Exception("speed");
            GD.Print("[Dream] ",move," px/sec draw ",slow," strike ",fast," stop ",beat.Stop);
        }
        GD.Print("[Dream] frame ",frame," count ",count);
        for(int n=0;n<=count;n++){
            float t=n==count?beat.Total:n/60f;
            r.breath=frame/60f;
            r.sprite.Position=Vector2.Up*(4.5f-4.5f*Mathf.Cos(r.breath*1.904f));
            r.Pose(i,point-r.body.Position,t,move=="F",Sweep(move,j),move=="D");
            if(n==(int)Math.Ceiling(beat.Contact*60)&&h.GlobalPosition.DistanceTo(point)>185)throw new Exception("miss");
            if(n==(int)(beat.Load*.8f*60)){
                if(i==2&&!sweep&&r.fingers.GlobalPosition.Y>r.upper.GlobalPosition.Y-46)throw new Exception("command");
                if(!r.spark.Visible)throw new Exception("spark");
                for(int k=0;k<3;k++)if(k!=i&&r.hands[k].Transform.IsEqualApprox(r.RestHand(k)))throw new Exception("no response");
            }
            if(Math.Abs(r.forearm.GlobalPosition.DistanceTo(r.upper.GlobalPosition)-99.32f*r.sprite.Scale.X)>.1f)throw new Exception("joint");
            await Capture();
        }
        if(!h.Transform.IsEqualApprox(r.RestHand(i))||r.burst.Visible||r.spark.Visible)throw new Exception("reset");
        if(!r.group.Position.IsZeroApprox()||r.eye.Visible||r.halo.Visible||r.strike.Visible||r.wake.Visible)throw new Exception("lingering");
        if(i==2)await Idle(19);
    }
    GD.Print("[Dream] interrupt frame ",frame);
    r.Gather();await Idle(49);r.Disrupt();await Idle(45);
    if(r.halo.Visible||r.eye.Visible||r.strike.Visible||r.charging||r.broken||!r.group.Position.IsZeroApprox())throw new Exception("interrupt");
    int hits=0;
    await r.Fly("D",0,point,()=>{hits++;if(!r.burst.Visible)throw new Exception("late");return Task.CompletedTask;});
    if(hits!=1||!r.hands[2].Transform.IsEqualApprox(r.RestHand(2)))throw new Exception("timing");
    await r.Fly("F",0,point,()=>{hits++;if(!r.strike.Visible)throw new Exception("missed lightning");return Task.CompletedTask;});
    if(hits!=2||r.eye.Visible||!r.group.Position.IsZeroApprox())throw new Exception("finisher");
    GD.Print("[Dream] HAND PASS frames=",frame);
    view.QueueFree();r.root.Free();
 }
}
#endif









