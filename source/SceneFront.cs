#nullable disable
using System;
using System.Numerics;
using static SlappyProps.SceneMath;

namespace SlappyProps;

/// <summary>Where something is before somebody: off the middle of their shoulders, the way their chest faces, x to a hand's own side.</summary>
internal static class SceneFront
{
    const float Nearly=1.45f;
    internal readonly record struct Front(Quaternion Chest,Vector3 Middle,float Size,float S)
    {
        public Vector3 Way(Vector3 v)=>Vector3.Transform(Mir(v,S),Chest);
        /// <summary>A way of the world's, in their own frame.</summary>
        public Vector3 Own(Vector3 way)=>Mir(Vector3.Transform(way,Quaternion.Inverse(Chest)),S);
        public Vector3 At(Vector3 v)=>Middle+Way(v)*Size;
        public Quaternion Turn(Quaternion q)=>Quaternion.Normalize(Chest*Mir(q,S));
    }
    internal static Front FrontOf(ActorPose a,Hand? side)=>new(a.Chest==default?Facing(a.Lips.Axis(Z)):a.Chest,(a.LeftShoulder+a.RightShoulder)/2,a.Reach/.524f,Sign(side));
    /// <summary>Where two hands do something with two things: how each is turned there, which side of it its hand is on.</summary>
    internal readonly record struct Meet(Vector3 At,Quaternion One,Vector3 OneSide,Quaternion Two,Vector3 TwoSide);
    // (that spot, but never nearer than their chest is out just there: the forearms go by before it, not through it)
    internal static Vector3 BeforeChest(ActorPose a,Front f,Vector3 at,float gap=.075f)
    {
        if(a.Room==null)return at;
        var off=Vector3.Transform(at-f.Middle,Quaternion.Inverse(f.Chest));float s=a.RoomScale;off.Z=MathF.Max(off.Z,a.Room.Ahead(off.Y-.09f*s,off.Y+.07f*s,s)+gap*s);
        return f.Middle+Vector3.Transform(off,f.Chest);
    }
    /// <summary>How far something is there, by then: come, left, gone back.</summary>
    internal static float ThereAndBack(float age,float come,float leaves,float go)=>Smooth(age/come)*(1-Smooth((age-leaves)/go));
    internal static Pose AtSocket(Prop p,Vector3 socket,Vector3 target,Quaternion q)
        =>new(target-Vector3.Transform((socket-p.Rig.Anchor)*p.Size,q),q);
    /// <summary>One arm's length.</summary>
    internal static float ArmOf(ActorPose a)=>a.Reach/1.14f;
    /// <summary>A hand gets there, with a step or a lean.</summary>
    internal static bool Near(ActorPose a,Hand hand,Vector3 pos)=>Vector3.Distance(pos,a.Shoulder(hand))<=a.Reach*Nearly;
}
