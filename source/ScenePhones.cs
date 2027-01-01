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

    /// <summary>How far under its middle it's held (its own metres): one in one piece about there, one that folds in the middle of its lower half.</summary>
    internal static float HeldLow(bool folds)=>folds?.0465f:.008f;
    /// <summary>How far it lies over to the thumb's side while that's at it, degrees: its near edge down in the hand. Flat on the fingers, the thumb would have to go through that edge.</summary>
    internal const float Tips=29;
    /// <summary>What the thumb's at by then.</summary>
    /// <param name="Page">How far down the page they are.</param>
    /// <param name="At">Where the thumb is over the screen or the keys (its own metres, from where it's held, x to the thumb's side).</param>
    /// <param name="On">How firmly it's on that (0: over it).</param>
    /// <param name="Over">How far the hand has let it slide, to get at those keys.</param>
    internal readonly record struct ThumbDoes(float Page,Vector2 At,float On,Vector2 Over);
    /// <summary>...and what's typed or scrolled from there: never the same twice, the same everywhere.</summary>
    /// <param name="keys">One with keys: nothing but typing on that.</param>
    internal static ThumbDoes Thumbed(long id,float t,bool keys)=>keys?Types(id,MathF.Max(t,0)):Scrolls(id,MathF.Max(t,0));

    // (its keys: three across, x to the thumb's side, four down. Which of them a thumb gets at with the hand there: it's let slide a little for the others)
    static readonly (Vector2 Over,(int Across,int Down)[] Keys)[] Reaches=
        [(new(.0075f,0),[(0,0),(0,1),(0,2),(0,3)]),(new(-.0065f,0),[(-1,0),(-1,1),(-1,2),(-1,3)]),(new(.0100f,-.0080f),[(1,0),(0,2),(0,3)])];
    internal static Vector2 KeyAt(int across,int down)=>new(across*.0148f,HeldLow(true)-.0405f-down*.0118f);
    static ThumbDoes Types(long id,float t)
    {
        var over=Reaches[0].Over;var was=KeyAt(0,0);
        for(int n=0;;n++)
        {
            var (slid,all)=Reaches[(n==0?0:(int)(Rnd(id,n+900)*2.99f))];int taps=5+(int)(Rnd(id,n+500)*9);float each=.23f+.10f*Rnd(id,n+700),comes=slid==over?.10f:.34f,lasts=comes+taps*each+.15f+.9f*Rnd(id,n+300);
            int key=(int)(Rnd(id,n+1100)*(all.Length-.01f));
            if(t<lasts||n>4000)
            {
                float u=t-comes;var hand=Vector2.Lerp(over,slid,Smooth(t/comes));var first=KeyAt(all[key].Across,all[key].Down);if(u<0)return new(0,Vector2.Lerp(was,first,Smooth(t/comes)),0,hand);
                // (over to the next one, down on it, up again)
                int k=Math.Min((int)(u/each),taps-1);float v=u/each-k;var from=first;for(int i=1;i<=k;i++){from=Key();key=Next(i);}
                return new(0,k==0?first:Vector2.Lerp(from,Key(),Smooth(v/.60f)),Ease((v-.50f)/.16f)*(1-Ease((v-.80f)/.18f)),hand);
            }
            for(int i=1;i<taps;i++)key=Next(i);was=Key();over=slid;t-=lasts;
            Vector2 Key()=>KeyAt(all[key].Across,all[key].Down);
            // (the same one twice now and then, as words have it)
            int Next(int i){float r=Rnd(id,n*31+i*7+1300);return r<.12f?key:(key+1+(int)((r-.12f)/.88f*(all.Length-1.01f)))%all.Length;}
        }
    }

    /// <summary>Along the way a thumb swings over a screen: 0 low and far over, 1 up at its near edge.</summary>
    static Vector2 Swing(float q)=>new(-.0068f+.014f*q+.0185f*q*q*q*q,-.012f+.038f*q);
    static ThumbDoes Scrolls(long id,float t)
    {
        float page=0,was=.9f;const float comes=.28f,runs=1.05f;
        for(int n=0;;n++)
        {
            float r=n==0?0:Rnd(id,n),a=Rnd(id,n+500),b=Rnd(id,n+700),c=Rnd(id,n+900);bool taps=r>.92f,back=r>.82f&&!taps,slow=r>.70f&&!back&&!taps;
            // from where to where, how long that takes; let go of while it still moves it runs on, slower and slower
            float from=taps?.25f+.5f*a:back?.95f-.1f*a:.02f+.12f*a,to=taps?from:back?.15f+.15f*b:.80f+.20f*b,pulls=taps?.16f:slow?.95f+.45f*c:.30f+.13f*c;
            float far=Swing(to).Y-Swing(from).Y,glides=taps||slow?0:far*1.5f/pulls*runs/3,lasts=comes+pulls+(glides!=0?runs+.10f+1.3f*c*c:.55f+1.1f*c);
            if(t<lasts||n>4000)
            {
                float u=t-comes,v=Math.Clamp(u/pulls,0,1);if(u<0)return new(page,Swing(Mix(was,from,Smooth(t/comes))),Ease((u+.06f)/.06f),default);
                // (the page goes with the thumb for as long as that's on it)
                float q=Mix(from,to,slow?Smooth(v):v*v*(1.5f-.5f*v)),w=Math.Clamp((u-pulls)/runs,0,1),let=1-w;
                return new(page+Swing(q).Y-Swing(from).Y+glides*(1-let*let*let),Swing(q),1-Ease((u-pulls)/.10f),default);
            }
            page+=far+glides;was=to;t-=lasts;
        }
        static float Mix(float x,float y,float by)=>x+(y-x)*by;
    }

    internal string RunScroll(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var r=p.Rig;var f=FrontOf(a,p.Side);float s=Sign(p.Side);bool stop=age>=j.Hold;float near=stop?MathF.Min(1,j.Hold/PhoneUp)*(1-Smooth((age-j.Hold)/PhoneDown)):Smooth(age/PhoneUp);
        bool folds=r.Opens>0;var (page,at,on,over)=Thumbed(p.Id,age-PhoneUp,folds);p.Played=page;p.Open=stop?1-Ease((age-j.Hold)/.35f):Ease((age-.40f)/.40f);
        // before their chest, near the middle, its screen to their eyes. It gives a little under a tap
        var goal=new Pose(f.At(new(.030f,-.110f-.0015f*on,.325f)),f.Turn(PhoneSeen*Rot(X,.020f*on)*Rot(Z,.04f*MathF.Sin(age*.7f))));
        // (where whoever has it has moved it to)
        var chest=f.Chest;goal=new(goal.At+Vector3.Transform(p.Works.Moved,chest)*ArmOf(a),Quaternion.Normalize(chest*p.Works.Turned*Quaternion.Inverse(chest)*goal.Turn));scene.Bring(p,goal,null,near,false);
        // the thumb of the hand that has it: over the screen all along, down on it
        p.Works.ThumbAt=new(-at.X*s,-.0062f-.011f*(1-on),at.Y-HeldLow(folds));p.Works.ThumbOn=Smooth((near-.55f)/.40f);p.Works.HandOver=new Vector3(-over.X*s,0,over.Y)*p.Works.ThumbOn;p.Works.Tipped=Tips*D*p.Works.ThumbOn;p.Action=p.Works.ThumbOn;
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

    /// <summary>How far before its middle the one that folds turns (its own metres): at its front edge. About its middle, its halves came to lie in each other and the keys stood through the cover.</summary>
    const float HingeAhead=.0058f;
    /// <summary>What moves on one: the page up its screen, the upper half of one that folds.</summary>
    internal void SamplePhone(Prop p)
    {
        var r=p.Rig;var b=p.Parts;
        if(r.Opens>0){var pin=new Vector3(r.Hinge[0],r.Hinge[1]-HingeAhead,r.Hinge[2]);b[2]=Part.Map(pin,pin,Rot(X,r.Opens*(1-Ease(p.Open))),Vector3.One);return;}
        if(r.Cards.Length<3)return;int first=(int)r.Cards[0],n=(int)r.Cards[1];float step=r.Cards[2],all=n*step;const float top=.034f,high=.0475f,low=-.0535f;
        for(int i=0;i<n;i++)
        {
            float rest=top-i*step,z=rest+p.Played;z-=all*MathF.Floor((z-low)/all);var pin=new Vector3(0,-.0058f,rest);
            // (in at the bottom, out at the top: narrower there, never over its edge)
            float h=step*.46f,lo=MathF.Max(z-h,low+.004f),hi=MathF.Min(z+h,high),tall=(hi-lo)/(2*h);b[first+i]=tall<.04f||p.Open<.02f&&p.Side==null?Gone(pin):Part.Map(pin,new(0,pin.Y,(lo+hi)/2),Quaternion.Identity,new(1,1,Math.Clamp(tall,.02f,1)));
        }
    }
}
