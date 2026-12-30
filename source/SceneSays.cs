#nullable disable
using System.Numerics;

namespace SlappyProps;

/// <summary>What the prop scene tells of each moment: what is heard, which hand is wanted where.</summary>
public static class SceneSays
{
    public readonly record struct Heard(long Actor,string What,Vector3 At,string Of="");     // (Of: which kind of prop it is)
    internal readonly record struct Reaching(long Actor,Hand Side,Vector3 Wrist);
    /// <summary>The other hand on a cap: where, which way it's on it, and round to where.</summary>
    internal readonly record struct CapHand(long Item,Vector3 At,Vector3 Axis,Vector3 Toward,float Size)
    {
        internal Vector3? Local {get;init;}                     // (where on it, its own way)
        internal string How {get;init;}                         // what it's got hold of there: none, a cap
        internal float Open {get;init;}                         // its fingers let go of it already
    }
}
