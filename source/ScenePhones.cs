#nullable disable
using System;
using System.Collections.Generic;
using System.Numerics;
using static SlappyProps.PropTurns;
using static SlappyProps.SceneFront;
using static SlappyProps.SceneMath;
using static SlappyProps.SceneSays;

namespace SlappyProps;

/// <summary>A phone in the hand: looked at, tapped, scrolled, held to the ear and talked into. One that folds is opened for that and shut again after.</summary>
internal sealed class ScenePhones(ISceneHands scene,List<FaceCue> faces,Dictionary<(long,Hand),CapHand> caps)
{
    const float PhoneUp=.80f,PhoneDown=.75f;
    internal static float Rnd(long a,int n){uint h=(uint)(a*2654435761u)^(uint)n*2246822519u;h^=h>>15;h*=0x2c1b3c6d;h^=h>>12;return (h&0xffff)/65535f;}

    /// <summary>What the thumb's at by then: how far down the page they are, where they touch it (its own metres), how firmly (0: off it). A few flicks, a look, a tap or two, never the same twice.</summary>
    internal static (float Page,Vector2 At,float On) Thumbed(long id,float t)
    {
        float page=0,from=0;int n=0;t=MathF.Max(t,0);
        for(;;n++)
        {
            float r=Rnd(id,n),q=Rnd(id,n+500);bool taps=r>.72f;float lasts=taps?.62f+.5f*q:.95f+1.5f*q*q;
            if(t<from+lasts||n>4000)
            {
                float u=t-from;
                if(taps){var at=new Vector2((Rnd(id,n+900)-.5f)*.040f,-.02f+(Rnd(id,n+1300)-.5f)*.060f);return (page,at,Ease((u-.10f)/.10f)*(1-Ease((u-.26f)/.10f)));}
                // (a flick: up the screen, let go of while it still runs)
                float k=Smooth(u/.30f);return (page+(.020f+.030f*q)*(1-MathF.Exp(-MathF.Max(u-.04f,0)*5.5f)),new(.006f*MathF.Sin(n),-.030f+.044f*k),Ease(u/.05f)*(1-Ease((u-.24f)/.10f)));
            }
            if(!taps)page+=(.020f+.030f*q);from+=lasts;
        }
    }

    internal string RunScroll(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var r=p.Rig;var f=FrontOf(a,p.Side);bool stop=age>=j.Hold;float near=stop?MathF.Min(1,j.Hold/PhoneUp)*(1-Smooth((age-j.Hold)/PhoneDown)):Smooth(age/PhoneUp);
        var (page,at,on)=Thumbed(p.Id,age-PhoneUp);p.Played=page;p.Open=stop?1-Ease((age-j.Hold)/.35f):Ease((age-.40f)/.40f);
        bool folds=r.Opens>0;
        // before their chest, near the middle, its screen to their eyes. It gives a little under a tap
        var goal=new Pose(f.At(new(.030f,-.110f-.0015f*on,.325f)),f.Turn(PhoneSeen*Rot(X,.020f*on)*Rot(Z,.04f*MathF.Sin(age*.7f))));scene.Bring(p,goal,null,near,false);
        // the other hand does it, if there's nothing in it; else it's this one's thumb, and only the phone moves
        var other=Other(p.Side.Value);
        if(near>.55f&&!stop&&scene.Held(p.Owner,other)==null&&!scene.Taken(p.Owner,other))
        {
            var spot=folds?new Vector3(at.X*.7f,-.0062f,-.052f+at.Y*.35f):new Vector3(at.X,-.0062f,at.Y+r.Anchor.Z*.5f);var off=-Y*(.016f*(1-on)+.002f);
            caps[(p.Owner,other)]=new(p.Id,p.World(spot+off),p.Grip.Axis(Y),f.Way(new(.75f,-.60f,.20f)),p.Size){Local=spot+off,How="screen"};
        }
        scene.Hear(j,0,age-.42f,folds?"flip":"unlock",p.Grip.At);
        scene.Watches(p.Owner,Use.Scroll,p.World(new(0,-.006f,.01f)),near*.95f);
        return stop&&age-j.Hold>=PhoneDown?"complete":null;
    }

    internal string RunCall(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var r=p.Rig;bool stop=age>=j.Hold;const float up=1.05f,down=.85f;float near=stop?MathF.Min(1,j.Hold/up)*(1-Smooth((age-j.Hold)/down)):Smooth((age-.12f)/(up-.12f));
        p.Open=stop?1-Ease((age-j.Hold-.35f)/.30f):Ease((age-.05f)/.32f);p.Played=0;
        var m=Calm(p.Id,a,age);float s=Sign(p.Side),k=a.Reach/.524f;
        // its ear end on the ear, slanting down past the cheek, its face to that. As far over and opened from the cheek as an arm has it at its ease: any other way
        // the wrist was bent as far as it goes, and with every nod the elbow swung right up or down for it (tests/Games, calls)
        var ear=m.At+m.Axis(X)*(s*.0780f*k)+m.Axis(Y)*(.0560f*k)-m.Axis(Z)*(.0900f*k);var (slant,open)=r.Opens>0?(60*D,-20*D):(72*D,20*D);
        var way=m.Axis(Y)*MathF.Cos(slant)-m.Axis(Z)*MathF.Sin(slant);var face=Vector3.Transform(-m.Axis(X)*s,Quaternion.CreateFromAxisAngle(way,open*s));var turn=Onto(Z,-Y,way,face);
        var at=AtSocket(p,new(r.Ear[0],r.Ear[1],r.Ear[2]),ear+m.Axis(X)*(s*.0040f*k),turn);
        // (round the front of the shoulder, not through it)
        scene.Bring(p,at with{At=at.At+(m.Axis(Z)*.05f+m.Axis(X)*(s*.04f))*(MathF.Sin(MathF.PI*near)*k)},null,near,false);
        scene.Hear(j,0,age-.10f,r.Opens>0?"flip":"unlock",p.Grip.At);if(stop&&j.Hold>.5f)scene.Hear(j,1,age-j.Hold-.4f,r.Opens>0?"flap":"unlock",p.Grip.At);
        // talk: a few words, then they listen, a nod to it
        float t=age-up-.3f;if(!stop&&t>0)
        {
            int n=(int)(t/2.6f);float u=t-n*2.6f;bool says=Rnd(p.Id,n)>.42f;float long_=1.1f+1.2f*Rnd(p.Id,n+70),w=says?Ease(u/.12f)*(1-Ease((u-long_)/.15f)):0;
            if(w>.01f){float jaw=.5f+.5f*MathF.Sin(u*13.1f+n);jaw*=.6f+.4f*MathF.Sin(u*5.3f+2*n);faces.Add(new(p.Owner,Use.Talk,.05f+.20f*MathF.Max(jaw,0),.10f*MathF.Max(0,MathF.Sin(u*4.1f)),0,0,0,0,.10f,w));}
        }
        return stop&&age-j.Hold>=down?"complete":null;
    }

    const float D=MathF.PI/180;
    readonly Dictionary<long,(Vector3 At,Quaternion Turn,float Age)> calm=new();
    /// <summary>Where their face is, for a phone that's held to it: after it softly, a finger's breadth behind at most. An arm doesn't go along with every nod.</summary>
    Pose Calm(long id,in ActorPose a,float age)
    {
        var chest=a.Chest;if(chest==default)return a.Lips;var back=Quaternion.Inverse(chest);var mid=(a.LeftShoulder+a.RightShoulder)/2;
        var at=Vector3.Transform(a.Lips.At-mid,back);var turn=Quaternion.Normalize(back*a.Lips.Turn);
        if(calm.TryGetValue(id,out var had)&&age>had.Age&&age-had.Age<.5f)
        {
            float k=1-MathF.Exp(-(age-had.Age)*2.2f),most=.014f*a.Reach/.524f;var off=at-had.At;var far=off.Length();at=had.At+off*MathF.Max(k,far>most?1-most/far:0);
            var round=2*MathF.Acos(Math.Clamp(MathF.Abs(Quaternion.Dot(had.Turn,turn)),0,1));turn=Quaternion.Slerp(had.Turn,turn,MathF.Max(k,round>.14f?1-.14f/round:0));
        }
        if(calm.Count>40)calm.Clear();calm[id]=(at,turn,age);return new(mid+Vector3.Transform(at,chest),Quaternion.Normalize(chest*turn));
    }

    /// <summary>What moves on one: the page up its screen, the upper half of one that folds.</summary>
    internal void SamplePhone(Prop p)
    {
        var r=p.Rig;var b=p.Parts;
        if(r.Opens>0){var pin=new Vector3(r.Hinge[0],r.Hinge[1],r.Hinge[2]);b[2]=Part.Map(pin,pin,Rot(X,r.Opens*(1-Ease(p.Open))),Vector3.One);return;}
        if(r.Cards.Length<3)return;int first=(int)r.Cards[0],n=(int)r.Cards[1];float step=r.Cards[2],all=n*step;const float top=.034f,high=.0475f,low=-.0535f;
        for(int i=0;i<n;i++)
        {
            float rest=top-i*step,z=rest+p.Played;z-=all*MathF.Floor((z-low)/all);var pin=new Vector3(0,-.0058f,rest);
            // (in at the bottom, out at the top: narrower there, never over its edge)
            float h=step*.46f,lo=MathF.Max(z-h,low+.004f),hi=MathF.Min(z+h,high),tall=(hi-lo)/(2*h);b[first+i]=tall<.04f||p.Open<.02f&&p.Side==null?Gone(pin):Part.Map(pin,new(0,pin.Y,(lo+hi)/2),Quaternion.Identity,new(1,1,Math.Clamp(tall,.02f,1)));
        }
    }
}
