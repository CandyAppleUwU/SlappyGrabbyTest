#nullable disable
using System;
using System.Collections.Generic;
using System.Numerics;
using static SlappyProps.PropTurns;
using static SlappyProps.SceneFront;
using static SlappyProps.SceneMath;
using static SlappyProps.SceneSays;

namespace SlappyProps;

/// <summary>What is peeled before it is eaten (a banana): the other hand takes it by its stalk and pulls its strips down, two and two.</summary>
internal sealed class ScenePeels(ISceneHands scene,Dictionary<(long,Hand),CapHand> caps)
{
    const int PeelFirst=16,PeelJoints=6;                       // (its strips' bones in the model, how many each has)
    static readonly Meet Hands=new(new(0.0216f,-0.3150f,0.3100f),new(-0.7071f,0.0000f,0.0000f,0.7071f),new(-0.8660f,0.0000f,-0.5000f),new(-0.8019f,-0.0653f,0.0000f,0.5939f),new(0.7910f,-0.1212f,-0.5997f));   // (a banana: as a glass that's stirred, held lower)
    /// <summary>It has a peel, and that's on it still.</summary>
    internal static bool Unpeeled(Prop p)=>p.Rig.Peels.Length>0&&!p.Uncapped;

    // How far down each strip is: the two on one side first, then the others
    static float Down(Prop p,int strip,float open){bool first=(strip is 0 or 3)==(p.Works.PeelBy>=0);return Ease(first?open*2:open*2-1);}

    /// <summary>One strip's joints, that far down. Its end: where a hand has it.</summary>
    static Vector3 Strip(Prop p,int strip,float down,Span<Part> into)
    {
        var all=p.Rig.Peels;var at=Vector3.Zero;var turn=Quaternion.Identity;Vector3 was=default,end=default;
        for(int j=0;j<PeelJoints;j++)
        {
            var q=all[strip*PeelJoints+j];var rest=new Vector3(q[0],q[1],q[2]);var axis=new Vector3(q[3],q[4],q[5]);
            at=j==0?rest:at+Vector3.Transform(rest-was,turn);was=rest;
            // (it comes away from its top: the lower joints after the upper ones)
            float mine=Math.Clamp(down*1.5f-.5f*(1-j/(PeelJoints-1f)),0,1);mine=mine*mine*(3-2*mine);
            turn=Quaternion.Normalize(turn*Quaternion.CreateFromAxisAngle(axis,q[6]*mine*MathF.PI/180));
            if(!into.IsEmpty)into[PeelFirst+strip*PeelJoints+j]=new(at-Vector3.Transform(rest,turn),turn,Vector3.One);
            if(j==PeelJoints-1)end=at+Vector3.Transform(new Vector3(p.Rig.PeelTip)-rest,turn);
        }
        return end;
    }
    /// <summary>Its peel, into the drawn parts.</summary>
    internal static void Peeled(Prop p,Part[] into){if(into==null||into.Length<PeelFirst+4*PeelJoints)return;for(int s=0;s<4;s++)Strip(p,s,Down(p,s,p.Uncapped?1:p.Open),into);}

    internal string RunPeel(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;
        if(j.Quick)
        {
            // (no hand for it: with that hand's own thumb)
            p.Open=Ease((age-.10f)/.80f);scene.Hear(j,0,age-.15f,"peel",p.Grip.At);
            if(age<1)return null;p.Uncapped=true;return "complete";
        }
        const float come=.75f,one=.95f,two=1.55f,takes=.48f,leaves=2.15f,go=.70f;
        var f=FrontOf(a,p.Side);var m=Hands;float near=ThereAndBack(age,come,leaves,go);
        scene.Bring(p,AtSocket(p,p.Rig.Anchor,f.At(m.At),f.Turn(m.One)),f.Way(m.OneSide),near);
        // (whichever side the other hand's on: those two come down first)
        if(j.Bit!=-2){var over=Vector3.Transform(a.Shoulder(Other(p.Side.Value))-p.Grip.At,Quaternion.Inverse(p.Grip.Turn));p.Works.PeelBy=over.X>=0?1:-1;if(age>.4f)j.Bit=-2;}
        p.Open=.5f*Ease((age-one)/takes)+.5f*Ease((age-two)/takes);
        if(age>.20f&&age<leaves+.10f)
        {
            // the pinch: on its stalk, down with the first two; up again to the others, and down with them
            int[] first=p.Works.PeelBy>=0?[0,3]:[1,2],then=p.Works.PeelBy>=0?[1,2]:[0,3];
            Vector3 Ends(int[] of)=>(Strip(p,of[0],Down(p,of[0],p.Open),default)+Strip(p,of[1],Down(p,of[1],p.Open),default))/2;
            float back=Smooth((age-one-takes+.02f)/(two-one-takes+.02f));
            var grab=Vector3.Lerp(Ends(first),Ends(then),back);
            // (never through it on its way back up: round its outside)
            grab.X+=p.Works.PeelBy*.035f*MathF.Sin(MathF.PI*back);
            caps[(p.Owner,Other(p.Side.Value))]=new(p.Id,p.World(grab),Vector3.Transform(Z,f.Turn(m.Two)),f.Way(m.TwoSide),p.Size){Local=grab,How="tab"};
        }
        scene.Hear(j,0,age-one,"peel",p.World(new Vector3(p.Rig.PeelTip)));scene.Hear(j,1,age-two,"peel",p.World(new Vector3(p.Rig.PeelTip)));scene.Watches(p.Owner,Use.Uncap,p.Grip.At,near);
        if(age<leaves+go)return null;
        j.Bit=-1;p.Uncapped=true;return "complete";
    }
}
