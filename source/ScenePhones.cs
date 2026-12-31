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
internal sealed class ScenePhones(ISceneHands scene,List<FaceCue> faces)
{
    const float PhoneUp=.80f,PhoneDown=.75f;
    internal static float Rnd(long a,int n){uint h=(uint)(a*2654435761u)^(uint)n*2246822519u;h^=h>>15;h*=0x2c1b3c6d;h^=h>>12;return (h&0xffff)/65535f;}

    /// <summary>How far under its middle it's held (its own metres): low enough for that hand's thumb to get at the keys.</summary>
    internal static float HeldLow(bool folds)=>folds?.060f:.042f;
    /// <summary>What the thumb's at by then: how far down the page they are, where it is over the screen or the keys (its own metres, from where it's held, x to the thumb's side), how firmly it's on that (0: over it). A few lines typed, a flick, a look, never the same twice.</summary>
    /// <param name="keys">One with keys: nothing but typing on that.</param>
    internal static (float Page,Vector2 At,float On) Thumbed(long id,float t,bool keys)
    {
        float page=0,from=0;var was=Key(0,0);t=MathF.Max(t,0);
        for(int n=0;;n++)
        {
            float r=Rnd(id,n),q=Rnd(id,n+500);int taps=r<(keys?.82f:.50f)?5+(int)(q*9):0;bool flick=!keys&&r>.60f;
            float each=.20f+.09f*Rnd(id,n+700),far=.020f+.030f*q,lasts=taps>0?taps*each+.20f+.7f*q:flick?1.05f+1.3f*q*q:.6f+.9f*q;
            Vector2 low=new(.0120f,.0005f),high=new(.0015f,.0105f);
            if(t<from+lasts||n>4000)
            {
                float u=t-from;
                // (over to the next one, down on it, up again)
                if(taps>0){int k=Math.Min((int)(u/each),taps-1);float v=u/each-k;return (page,Vector2.Lerp(k==0?was:Key(n,k-1),Key(n,k),Smooth(v/.55f)),Ease((v-.48f)/.17f)*(1-Ease((v-.80f)/.18f)));}
                if(!flick)return (page,was,0);
                // (a flick: up the screen, let go of while it still runs)
                float w=u-.22f;return (page+far*(1-MathF.Exp(-MathF.Max(w-.04f,0)*5.5f)),w<0?Vector2.Lerp(was,low,Smooth(u/.22f)):Vector2.Lerp(low,high,Smooth(w/.28f)),Ease((w+.05f)/.05f)*(1-Ease((w-.22f)/.10f)));
            }
            if(taps>0)was=Key(n,taps-1);else if(flick){page+=far;was=high;}from+=lasts;
        }
        // (a thumb goes round where it grows from, a finger's breadth nearer and further at most: the keys there are along that)
        Vector2 Key(int n,int k){float a=MathF.Floor(Rnd(id,n*31+k*7+900)*4.99f)/4-.5f,b=MathF.Floor(Rnd(id,n*31+k*7+1300)*2.99f)-1;return (keys?new Vector2(.0128f,.0292f):new Vector2(.0070f,.0055f))+(keys?new Vector2(.0050f,-.0050f):new Vector2(.0100f,-.0100f))*a+new Vector2(.0012f,.0012f)*b;}
    }

    internal string RunScroll(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var r=p.Rig;var f=FrontOf(a,p.Side);float s=Sign(p.Side);bool stop=age>=j.Hold;float near=stop?MathF.Min(1,j.Hold/PhoneUp)*(1-Smooth((age-j.Hold)/PhoneDown)):Smooth(age/PhoneUp);
        bool folds=r.Opens>0;var (page,at,on)=Thumbed(p.Id,age-PhoneUp,folds);p.Played=page;p.Open=stop?1-Ease((age-j.Hold)/.35f):Ease((age-.40f)/.40f);
        // before their chest, near the middle, its screen to their eyes. It gives a little under a tap
        var goal=new Pose(f.At(new(.030f,-.110f-.0015f*on,.325f)),f.Turn(PhoneSeen*Rot(X,.020f*on)*Rot(Z,.04f*MathF.Sin(age*.7f))));scene.Bring(p,goal,null,near,false);
        // the thumb of the hand that has it: over the screen all along, down on it
        p.Works.ThumbAt=new(-at.X*s,-.0062f-.011f*(1-on),at.Y-HeldLow(folds));p.Works.ThumbOn=Smooth((near-.55f)/.40f);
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
