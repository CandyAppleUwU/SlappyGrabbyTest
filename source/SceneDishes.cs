#nullable disable
using System;
using System.Collections.Generic;
using System.Numerics;
using static SlappyProps.PropTurns;
using static SlappyProps.SceneFront;
using static SlappyProps.SceneMath;
using static SlappyProps.SceneSays;

namespace SlappyProps;

/// <summary>What is done with a dish and what goes with it: eaten with a fork, a spoon, chopsticks, filled with a ladle, turned with a spatula.</summary>
internal sealed class SceneDishes(ISceneHands scene,Dictionary<long,Prop> items,Dictionary<long,ActorPose> actors,List<Heard> heard,List<FaceCue> faces,Dictionary<(long,Hand),CapHand> caps,List<Reaching> reaches)
{
    /// <summary>Something to eat off with a fork: a piece of cake, a bowl of soup, a cup of noodles.</summary>
    internal static bool Eaten(Prop p)=>p.Rig.Eats.Length>0&&p.Fill>.001f;
    /// <summary>In how many mouthfuls it's gone.</summary>
    internal static int Mouthfuls(PropRig r)=>r.Lifts.Length>2?Noodles:r.Bites.Length>0?r.Bites.Length:14;
    const int Noodles=26;                                  // (a cup of them: a minute and a half)
    /// <summary>What one's eaten with, of what there is: the one that's meant for it, or a spoon for a fork's.</summary>
    internal static bool EatsWith(Prop tool,Prop dish)=>tool.Rig.Kind=="cutlery"&&tool.Rig.Dip.Length>3&&(tool.Type==dish.Rig.Eats||tool.Type is "rp_fork" or "rp_soupspoon"&&dish.Rig.Kind=="dish");

    /// <summary>Why something can't be eaten, filled or turned with that. Null: it can. (sure: a pair did it already, however far off it looks)</summary>
    internal string WhyNot(Use of,Prop p,Prop t,long who,bool sure)
    {
        var a=actors[who];var side=p.Side.Value;bool theirs=t!=null&&t.Side!=null&&t.Owner!=who;
        if(of==Use.Dine)
        {
            if(p.Rig.Kind!="cutlery"||t==null||t.Busy||!Eaten(t)||!EatsWith(p,t)||theirs)return "Nothing to eat with that";
            return sure||t.Side!=null||Near(a,side,DineFrom(p,t,FrontOf(a,p.Side)))?null:"Too far away";
        }
        if(of==Use.Flip)
        {
            if(p.Rig.Kind!="cutlery"||t==null||t.Rig.Kind!="grill")return "Stand at a grill";
            return sure||Vector3.Distance(t.World(new(0,0,.86f)),a.Shoulder(side))<=1.25f*a.Reach/.524f?null:"Too far away. Step closer.";
        }
        if(t==null||t.Busy||!scene.Open(t.Rig)||t.Rig.Bail.Length>0||t.Fill>=.99f||theirs)return "Hold a bowl, or put one down by the pot";
        if(PotFor(t.Grip.At,a.Reach/.524f)==null)return "Put a pot of soup down in reach";
        return sure||t.Side!=null||Near(a,side,t.Grip.At)?null:"Too far away";
    }

    /// <summary>Where the wrist is as a fork goes into what stands there: up to that first.</summary>
    internal Vector3? DineReach(long tool,long dish)=>items.TryGetValue(tool,out var p)&&p.Side!=null&&items.TryGetValue(dish,out var g)&&actors.TryGetValue(p.Owner,out var a)?DineFrom(p,g,FrontOf(a,p.Side)):null;
    internal static Vector3 DineFrom(Prop p,Prop g,Front f)=>g.World(new(0,0,g.Rig.Kind=="drink"?g.Rig.Rim[2]:g.Rig.Heap.Length==5?g.Rig.Heap[1]:.03f))+(Y*.125f+f.Way(X)*.14f-f.Way(Z)*.09f)*p.Size;

    // Down into it, up to the mouth, and again for as long as it's gone on with
    const float DineComes=.75f,DineEach=2.85f,DineGoes=.80f,DineTakes=.52f,DineThere=1.62f;
    internal string RunDine(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var g=j.T;if(g==null||!items.ContainsKey(g.Id))return "gone";
        var r=g.Rig;int all=Mouthfuls(r);bool strands=r.Lifts.Length>2;float each=DineEach+(strands?.55f:0),leaves=strands?2.35f:1.92f;
        if(j.Bit<0){if(g.Fill<.001f)return "nothing left";j.Bit=0;j.From=DineComes+MathF.Max(0,MathF.Floor((age-DineComes)/each))*each;}
        float t=age-j.From;bool stop=age>=j.Hold;
        if(!j.Ends&&(g.Fill<=.001f&&t>=leaves+.45f||stop&&(t<.10f||t>=leaves+.45f))){j.Ends=true;j.EndAt=age;}
        else if(!j.Ends&&t>=each){j.From+=each;t-=each;j.Heard=0;j.Bit++;}
        float near=j.Ends?1-Smooth((age-j.EndAt)/DineGoes):Smooth(age/DineComes);
        var f=FrontOf(a,p.Side);float s=Sign(p.Side);var m=a.Lips;var lips=a.Seam!=default?a.Seam:m.At;
        // the plate: before them, flat, a hand's breadth under the chin
        if(g.Side!=null){var gf=FrontOf(a,g.Side);scene.Bring(g,new(gf.At(new(.045f,strands?-.215f:-.235f,.300f)),Level(gf)),null,near);}
        // where the fork goes in: the next piece of it; the surface, somewhere else each time
        int gone=Math.Clamp(all-(int)MathF.Round(g.Fill*all),0,all-1);var into=r.Bites.Length>0&&Math.Min(gone,r.Bites.Length-1) is var next?new Vector3(r.Bites[next][0],r.Bites[next][1],r.Bites[next][2]):new Vector3(.020f*MathF.Cos(j.Bit*2.4f),.020f*MathF.Sin(j.Bit*2.4f),r.Surface(g.Fill).z-.004f);
        if(strands)into.Z=r.Heap[2]+(r.Heap[1]-r.Heap[2])*g.Fill+.002f;
        var dish=g.World(into);var up=Y;float dt=Smooth(t/.36f)*(1-Smooth((t-.62f)/.30f)),mouth=j.Ends&&t<.4f?0:Smooth((t-.84f)/.66f)*(1-Smooth((t-leaves)/.62f));
        // its handle to the hand: up, out to its side, a little ahead - off a table, more to the side and back: the forearm comes down to that. At the mouth it comes in from that side, nearly level
        var ahead=f.Way(Z);var own=f.Way(X);var down=g.Side==null?Unit(-own*.80f-up*.55f+ahead*.25f,-Y):Unit(-own*.64f-up*.72f-ahead*.27f,-Y);var level=Unit(-m.Axis(Z)*.86f-own*.50f+up*.06f,-Z);
        // (as one turn of the whole hand, the fork in it staying as it's held: toward them as it goes in, its hollow up at the mouth. The
        // easiest way there is for that arm, its elbow low all along. A spoon in soup's level all the way)
        bool soup=r.Kind=="drink";Quaternion into_=Onto(Z,-Y,soup?g.Side==null?Unit(-own*.75f-up*.60f+ahead*.25f,-Y):Unit(-own*.72f-up*.45f-ahead*.45f,-Y):down,g.Side==null?Unit(own*(soup?.60f:.70f)+up*.80f+ahead*.10f,Y):soup?up:Unit(-own*.47f+up*.64f-ahead*.61f,Y)),out_=Onto(Z,-Y,level,Unit(up+m.Axis(Z)*.12f,Y));
        // (off a table it points away from them, at the mouth back at them: round past their middle in between, not over the top)
        var turn=Quaternion.Slerp(into_,out_,mouth);if(g.Side==null){var past=Onto(Z,-Y,Unit(-own*.94f+up*.10f+ahead*.12f,-X),Unit(up-ahead*.2f,Y));turn=Quaternion.Slerp(Quaternion.Slerp(into_,past,mouth),Quaternion.Slerp(past,out_,mouth),mouth);}
        var dip=new Vector3(p.Rig.Dip[0],p.Rig.Dip[1],p.Rig.Dip[2]);var over=dish+up*(.075f*p.Size);var at=Vector3.Lerp(over,dish+ahead*(.010f*Ease((t-.36f)/.2f)),dt);
        // (up in a bow, clear of the plate's edge, not straight through the chin)
        var there=lips+m.Axis(Z)*((strands?.014f:.010f-.022f*Ease((t-1.40f)/.14f)*(1-Ease((t-leaves+.18f)/.16f)))*p.Size)+m.Axis(Y)*(-.004f*p.Size);at=Vector3.Lerp(at,there,mouth)+(m.Axis(Z)*.035f-up*.012f)*(MathF.Sin(MathF.PI*mouth)*p.Size);
        // (the hand a little further round it than its hollow: so far, no wrist minds)
        scene.Bring(p,AtSocket(p,dip,at,turn),Vector3.Transform(Vector3.Transform(-Y,turn),Quaternion.CreateFromAxisAngle(Vector3.Transform(Z,turn),s*.45f)),Math.Clamp(near,0,1),false);
        // it's on it; it's off it
        if(t>=DineTakes&&(j.Heard&1)==0&&!j.Ends){j.Heard|=1;heard.Add(new(p.Owner,strands?"noodles":r.Kind=="drink"?"scoop":"fork",dish,g.Type));}
        if(t>=DineThere&&(j.Heard&2)==0&&(j.Heard&1)!=0){j.Heard|=2;g.Fill=MathF.Max(0,MathF.Round(g.Fill*all-1)/all);if(g.Fill<.001f)g.Fill=0;heard.Add(new(p.Owner,strands?"slurp":r.Kind=="drink"?"sip":"munch",lips,g.Type));}
        float has=(j.Heard&1)==0?0:Ease((t-DineTakes+.02f)/.09f)*(strands?1-Ease((t-leaves+.12f)/.12f):1-Ease((t-DineThere+.06f)/.10f));
        g.Works.BiteShown=j.Ends&&(j.Heard&1)==0?0:has;g.Works.BiteBy=p.Id;g.Works.BiteOn=dip;g.Works.BiteAt=p.World(dip);g.Works.BiteTurn=strands?Facing(ahead)*Upright:p.Grip.Turn*Quaternion.Inverse(Onto(Z,-Y,Y,Z));g.Works.BitePulled=strands?Smooth((t-DineThere+.10f)/(leaves-DineThere+.02f))*.125f:0;
        // (chopsticks: open, shut on it)
        p.Open=1-Ease((t-.40f)/.12f)*(1-Ease((t-leaves+.05f)/.12f));
        // the mouth: open for it, shut on it, chewing
        float open=Ease((t-1.12f)/.32f)*(1-Ease((t-DineThere+.02f)/.10f)),had=t-(strands?leaves-.1f:DineThere+.10f);if(had<0&&age>DineComes+each&&(j.Heard&2)==0)had=t+each-(strands?leaves-.1f:DineThere+.10f);bool eats=(j.Heard&2)!=0||j.Bit>0&&t<1f;
        float chew=eats?Ease(had/.18f)*(1-Ease((had-1.55f)/.30f)):0,jaw=.5f-.5f*MathF.Cos(MathF.Max(had,0)*10.2f),gulp=eats?Ease((had-1.65f)/.10f)*(1-Ease((had-1.95f)/.15f)):0;float suck=strands&&t>DineThere-.05f&&t<leaves?1:0,show=MathF.Max(MathF.Max(open>0?Ease(open*4):0,chew),MathF.Max(gulp,suck));
        if(show>.01f&&age>.3f)faces.Add(new(p.Owner,Use.Bite,.55f*open+chew*(.02f+.13f*jaw)+.10f*suck,chew*(.10f+.14f*(1-jaw))+.55f*suck,gulp,0,0,.10f*open+.10f*chew,.12f*chew,show));
        scene.Watches(p.Owner,Use.Dine,dish,near*(1-mouth)*.75f);
        if(g.Side==null&&!j.Ends)Down(a,p.Owner,p.Side.Value,DineFrom(p,g,f));
        if(j.Ends&&age-j.EndAt>=DineGoes){g.Works.BiteShown=0;return "complete";}
        return null;
    }

    // (a plate, a bowl: level, its near side to them, however they're bent)
    static Quaternion Level(Front f)=>Quaternion.Normalize(Facing(f.Way(Z))*Rot(Y,MathF.PI)*Upright);
    /// <summary>Something lower than an arm gets from where they stand: they bend down to it, as long as this is said.</summary>
    internal void Down(ActorPose a,long who,Hand side,Vector3 wrist)
    {
        if(Vector3.Distance(wrist,a.Shoulder(side))>.80f*ArmOf(a))reaches.Add(new(who,side,wrist));
    }

    /// <summary>(Something as wide as a bowl, drunk from) the other hand on its rim too, if that's got nothing.</summary>
    internal void Steadied(Prop p,ActorPose a)
    {
        var other=Other(p.Side.Value);if(scene.Held(p.Owner,other)!=null||scene.Taken(p.Owner,other))return;
        var mid=new Vector3(0,0,p.Rig.Wall[^1][0]*.62f);var to=Unit(Flat(a.Shoulder(other)-a.Shoulder(p.Side.Value)),X);
        caps[(p.Owner,other)]=new(p.Id,p.World(mid),p.Grip.Axis(Z),Unit(FrontOf(a,p.Side).Way(-Z)*.86f-to*.50f,Z),p.Size){Local=mid,How="side"};
    }

    internal static Vector3 HandOver(Vector3 shoulder,Vector3 at,float size)=>at+Unit(shoulder-at,Y)*(.15f*size);
    /// <summary>Where the hand's to be for something that stands on the floor, or no higher than their knees. Null: higher, or one of the older ones.</summary>
    internal Vector3? LowWrist(long who,Prop p,Hand hand)=>p.Placed&&GrabbySlappy.PartyKinds.Bends(p.Type)&&actors.TryGetValue(who,out var a)&&a.Shoulder(hand) is var from&&from.Y-p.Grip.At.Y>1.45f*a.Reach?HandOver(from,p.Grip.At,p.Size):null;
    /// <summary>Where the hand's to be to put it down there, low as that is: they bend down with it. (Null: one of the older ones, let go of from as far as an arm gets.)</summary>
    internal Vector3? PutWrist(long who,Prop p,Vector3 spot)=>GrabbySlappy.PartyKinds.Bends(p.Type)&&p.Side is {} side&&actors.TryGetValue(who,out var a)?HandOver(a.Shoulder(side),spot+Y*((p.Rig.Anchor.Z-(p.Rig.Box.Length==6?p.Rig.Box[2]:0))*p.Size*(p.Rig.Lies?0:1)),p.Size):null;

    // ---- a ladle. Out of whichever pot stands nearest the bowl
    internal const float PotNear=1.35f;
    internal Prop PotFor(Vector3 by,float size){Prop best=null;float near=PotNear*MathF.Max(size,.6f);foreach(var q in items.Values)if(q.Rig.Bail.Length>0&&q.Placed&&q.Lies==null&&q.Fill>.01f&&Vector3.Distance(q.Grip.At,by) is var d&&d<near)(best,near)=(q,d);return best;}
    /// <summary>Where the hand is with the ladle down in that pot: up to it first.</summary>
    internal static Vector3 LadleReach(Prop pot)=>pot.World(new(0,0,LadleDeep(pot)))+Y*(.19f*pot.Size);
    static float LadleDeep(Prop pot)=>MathF.Max(pot.Rig.Surface(pot.Fill).z-.034f,pot.Rig.Wall[0][0]+.036f);
    const float LadleOver=.85f,LadleIn=1.20f,LadleOut=2.00f,LadleTips=2.85f,LadleEnds=3.75f,LadleBack=.85f;
    internal string RunLadle(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var g=j.T;if(g==null||!items.ContainsKey(g.Id))return "gone";
        var pot=PotFor(g.Grip.At,a.Reach/.524f);if(pot==null&&(j.Heard&1)==0)return "nothing left";
        float near=ThereAndBack(age,LadleOver,LadleEnds,LadleBack);var f=FrontOf(a,p.Side);var up=Y;
        var from=pot!=null?pot.World(new(0,0,pot.Rig.Rim[2])):j.P.Works.PotAt;if(pot!=null)j.P.Works.PotAt=from;
        // the bowl in the other hand: beside the pot, not over it - on that hand's side, a little nearer to them, its rim just above the pot's
        if(g.Side!=null)
        {
            var gf=FrontOf(a,g.Side);var off=gf.Own(from-gf.Middle)/gf.Size;
            // (no lower than an open hand gets with its wrist easy, no further out to the side than that's before them)
            var by=BeforeChest(a,gf,gf.At(new(Math.Clamp(off.X+.190f,.10f,.215f),Math.Clamp(off.Y+.020f,-.335f,-.200f),Math.Clamp(off.Z-.050f,.270f,.340f))),.110f);
            scene.Bring(g,new(by,Level(gf)),null,near);
        }
        var rim=g.World(new(0,0,g.Rig.Rim[2]));
        var low=pot!=null?pot.World(new(0,0,LadleDeep(pot))):from-up*.06f;
        // over it, in, up again full, across, tipped, back
        float in_=Smooth((age-LadleOver+.10f)/(LadleIn-LadleOver+.10f))*(1-Smooth((age-1.55f)/(LadleOut-1.55f))),over=Smooth((age-LadleOut+.10f)/(LadleTips-LadleOut-.05f)),tips=Smooth((age-LadleTips+.12f)/.42f)*(1-Smooth((age-LadleEnds+.25f)/.25f));
        var hover=from+up*(.075f*p.Size);var at=Vector3.Lerp(Vector3.Lerp(hover,low,in_),rim+up*(.045f*p.Size),over)+up*(.04f*MathF.Sin(MathF.PI*over)*p.Size);
        // (upright, its handle a little to the hand. Tipped by a turn of the forearm, the wrist straight: its top over to that hand's own side)
        var to=Unit(Flat(a.Shoulder(p.Side.Value)-at),f.Way(-Z));var own=Unit(Flat(f.Way(X))-to*Vector3.Dot(f.Way(X),to),f.Way(X));
        bool stands=g.Side==null;var lean=Unit(up+to*(.42f-(stands?.40f*over:0))+own*(.10f+(stands?0:.50f*over*(1-Smooth((age-LadleEnds)/.3f)))),Y);var (sin,cos)=MathF.SinCos(.86f*tips);var q=Onto(Z,Y,Unit(lean*cos+own*sin,Y),to);
        scene.Bring(p,AtSocket(p,new(0,0,.006f),at,q),up*sin-own*cos,near,false);
        if(age>=1.42f&&(j.Heard&1)==0&&pot!=null){j.Heard|=1;j.P.Works.PotAt=from;heard.Add(new(p.Owner,"scoop",low,pot.Type));j.P.Works.Pot=pot.Id;}
        if((j.Heard&1)!=0&&items.TryGetValue(j.P.Works.Pot,out var had))
        {
            float left=1-Ease((age-LadleTips-.10f)/.45f);had.Works.BiteShown=(j.Heard&1)!=0&&age<LadleEnds?Ease((age-1.42f)/.1f)*left:0;had.Works.BiteBy=p.Id;had.Works.BiteOn=new(0,0,p.Rig.Dip[2]+.004f);had.Works.BiteAt=p.World(had.Works.BiteOn);had.Works.BiteTurn=q;
            if(age>=LadleTips+.12f&&(j.Heard&2)==0)
            {
                j.Heard|=2;float ml=MathF.Min(MathF.Min(g.Capacity*.36f,g.Capacity-g.Ml),had.Ml);var tops=had.Tops&GlassTops.Soups;bool empty=g.Ml<.3f;
                if(ml>.5f){scene.PourIn(g,had,ml);had.Fill=Math.Clamp(had.Fill-ml/had.Capacity,0,1);g.Tops=(empty?g.Tops&~GlassTops.Soups:g.Tops)|tops&GlassTops.Can(g.Rig);heard.Add(new(p.Owner,"ladle",rim,g.Type));}
            }
        }
        scene.Watches(p.Owner,Use.Ladle,Vector3.Lerp(from,rim,over),near*.7f);
        // (a pot on the floor, a bowl there: down to it as long as there's something to do down there)
        if(pot!=null&&age<LadleOut)Down(a,p.Owner,p.Side.Value,LadleReach(pot));else if(age<LadleEnds)Down(a,p.Owner,p.Side.Value,g.Side==null?rim+up*(.20f*p.Size):from+up*(.24f*p.Size));
        return age>=LadleEnds+LadleBack?"complete":null;
    }

    // ---- what of them moves
    internal void SampleDish(Prop p)
    {
        var r=p.Rig;var b=p.Parts;
        if(r.Kind=="dish"&&r.Lifts.Length==0){int all=r.Bites.Length,at=Math.Clamp(all-(int)MathF.Round(p.Fill*all),0,all);for(int i=0;i<=all;i++)if(i!=at)b[2+i]=Gone(r.Anchor);}
        if(r.Heap.Length==5){var h=r.Heap;float u=p.Fill,s=1-u;b[(int)h[0]]=u<=.001f?Gone(new(0,0,h[2])):Part.Map(new(0,0,h[1]),new(0,0,h[2]+(h[1]-h[2])*u),Quaternion.Identity,new(1+(h[3]-1)*s,1+(h[4]-1)*s,1));}
        Mouthful(p,b);
    }
    /// <summary>The mouthful that's on a fork: its own bone, put there.</summary>
    internal static void Mouthful(Prop p,Span<Part> b)
    {
        Mouthful(p,b,p.Grip,p.Works.BiteAt,p.Works.BiteTurn);
    }
    /// <summary>...as they're drawn: a hand's a moment behind what it's asked, and what's on the fork goes with the fork.</summary>
    internal static void Mouthful(Prop p,Span<Part> b,Pose drawn,Pose tool,Prop with)
    {
        var by=Quaternion.Normalize(tool.Turn*Quaternion.Inverse(with.Grip.Turn));
        Mouthful(p,b,drawn,EffectCues.Socket(with.Rig,tool.At,tool.Turn,with.Size,p.Works.BiteOn),p.Rig.Lifts.Length>2?p.Works.BiteTurn:Quaternion.Normalize(by*p.Works.BiteTurn));
    }
    static void Mouthful(Prop p,Span<Part> b,Pose dish,Vector3 bite,Quaternion lies)
    {
        var r=p.Rig;var back=Quaternion.Inverse(dish.Turn);var at=r.Anchor+Vector3.Transform(bite-dish.At,back)/MathF.Max(p.Size,.01f);var turn=Quaternion.Normalize(back*lies);
        if(r.Morsel.Length>1){var rest=new Vector3(0,0,r.Morsel[1]);b[(int)r.Morsel[0]]=p.Works.BiteShown<.02f?Gone(rest):Part.Map(rest,at,turn,new(p.Works.BiteShown));}
        if(r.Lifts.Length>2)
        {
            // strands: down from the chopsticks, swinging a little; drawn in at the lips from their upper end
            int first=(int)r.Lifts[0],n=(int)r.Lifts[1];float step=r.Lifts[2];var down=Vector3.Transform(-Y,back);var swing=Vector3.Transform(X,turn);float t=p.Works.BitePulled*40+p.Fill*9;
            // (still over the cup: no longer than it's deep there. They hung out through its bottom)
            float all=MathF.Max((n-1)*step-p.Works.BitePulled,.001f),room=1;if(r.Heap.Length==5){float aside=Math.Clamp((new Vector2(at.X,at.Y).Length()-.045f)/.04f,0,1),deep=Math.Clamp((at.Z-r.Heap[2])/all,.05f,1);room=deep+(1-deep)*aside;}
            for(int i=0;i<n;i++){var rest=new Vector3(0,0,-i*step);if(p.Works.BiteShown<.02f){b[first+i]=Gone(rest);continue;}float d=MathF.Max(0,i*step-p.Works.BitePulled);var on=at+down*(d*room*p.Works.BiteShown)+swing*(.004f*MathF.Sin(t+i*.9f)*d/.1f);b[first+i]=Part.Map(rest,on,Quaternion.Normalize(Between(-Z,down)),i*step<p.Works.BitePulled-step*.5f?new(.02f):new(p.Works.BiteShown,p.Works.BiteShown,MathF.Max(room,.1f)));}
        }
    }
    static Quaternion Between(Vector3 a,Vector3 b)=>Ape.Posing.TwoBone.Between(a,b);
    internal void SampleCutlery(Prop p){if(p.Type!="rp_chopsticks")return;var pin=new Vector3(0,0,-.045f);float o=.055f*p.Open;p.Parts[1]=Part.Map(pin,pin,Rot(Y,-o),Vector3.One);p.Parts[2]=Part.Map(pin,pin,Rot(Y,o),Vector3.One);}

    // ---- a spatula: under something on the grill, up, over
    const float FlipComes=.62f,FlipUnder=.95f,FlipOver=1.40f,FlipGoes=.70f;
    /// <summary>When it leaves the grill: seconds after it's begun.</summary>
    internal const float FlipAt=1.02f;
    // (it comes in from their own side, the handle on the hand's: so far round, the wrist turns it over and nothing's strained)
    static Vector3 FlipFrom(ActorPose a,Prop p,Vector3 spot)=>Vector3.Transform(Unit(Flat(spot-a.Shoulder(p.Side.Value)),FrontOf(a,p.Side).Way(Z)),Quaternion.CreateFromAxisAngle(Y,Sign(p.Side)*-.75f));
    static Vector3 FlipHeld(Vector3 ahead)=>Unit(ahead*.73f-Y*.68f,Z);
    /// <summary>Where the hand is while something's turned there: up to that first.</summary>
    internal Vector3? FlipReach(long id,Vector3 spot)=>items.TryGetValue(id,out var p)&&p.Side!=null&&p.Rig.Dip.Length>2&&actors.TryGetValue(p.Owner,out var a)&&FlipHeld(FlipFrom(a,p,spot)) is var way?AtSocket(p,new(p.Rig.Dip[0],p.Rig.Dip[1],p.Rig.Dip[2]),spot,Onto(Z,Y,way,Y)).At:null;
    internal string RunFlip(ISceneJob j,ActorPose a,float age)
    {
        var p=j.P;var g=j.T;if(g==null||!items.ContainsKey(g.Id))return "gone";
        float near=ThereAndBack(age,FlipComes,FlipOver,FlipGoes);var f=FrontOf(a,p.Side);var spot=p.Works.WorkAt is {} at?at:g.World(new(0,0,g.Rig.Spots.Length>0?g.Rig.Spots[0][2]:.86f));
        // flat, from their side: a hand's breadth before it, in under it, up with a turn of the wrist
        float own=Sign(p.Side);var ahead=FlipFrom(a,p,spot);var up=Y;float under=Smooth((age-FlipComes+.08f)/(FlipUnder-FlipComes+.08f)),lift=Smooth((age-FlipUnder)/.16f)*(1-Smooth((age-1.18f)/.22f)),turn=Smooth((age-FlipAt+.05f)/.20f)*(1-Smooth((age-1.24f)/.24f));
        var tip=spot+up*(.004f+.115f*lift)-ahead*(.110f*(1-under));var way=FlipHeld(ahead);var q=Onto(Z,Y,way,up);var over=Quaternion.CreateFromAxisAngle(way,own*1.8f*turn);q=Quaternion.Normalize(over*q);
        var hand=Vector3.Transform(Vector3.Transform(Y,q),Quaternion.CreateFromAxisAngle(way,own*2.62f));
        scene.Bring(p,AtSocket(p,new(p.Rig.Dip[0],p.Rig.Dip[1],p.Rig.Dip[2]),tip,q),hand,near,false);
        // (what's in the other hand: out of the way of it, off to that side)
        if(scene.Held(p.Owner,Other(p.Side.Value)) is {Busy:false} q_)scene.Bring(q_,q_.Grip with{At=q_.Grip.At+(Unit(Flat(a.Shoulder(q_.Side.Value)-a.Shoulder(p.Side.Value)),X)*.13f-f.Way(Z)*.07f)*(a.Reach/.524f)},null,near);
        scene.Hear(j,0,age-FlipAt,"turned",spot);scene.Watches(p.Owner,Use.Flip,spot,near*.8f);
        return age>=FlipOver+FlipGoes?"complete":null;
    }
}
