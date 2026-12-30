#nullable disable
using System.Numerics;

namespace SlappyProps;

/// <summary>What a movement of its own asks of the prop scene: what a hand has, something brought somewhere, heard, looked at.</summary>
internal interface ISceneHands
{
    Prop Held(long actor,Hand hand);
    /// <summary>That hand is at something else.</summary>
    bool Taken(long actor,Hand hand);
    void Bring(Prop p,Pose goal,Vector3? way,float near,bool round=true);
    void Hear(ISceneJob j,int which,float since,string what,Vector3 at);
    void Watches(long who,Use of,Vector3 spot,float much);
    /// <summary>A glass, a cup, a bowl: something gets poured into it, and it has no cap.</summary>
    bool Open(PropRig rig);
    void PourIn(Prop into,Prop from,float ml);
}
