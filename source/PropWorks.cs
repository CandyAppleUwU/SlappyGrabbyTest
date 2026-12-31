#nullable disable
using System.Numerics;

namespace SlappyProps;

/// <summary>What a thing's doing just now, or has on it: a mouthful, a peel, where it's worked at.</summary>
internal sealed class PropWorks
{
    /// <summary>A mouthful of it, on whatever took it: where, how it lies, how much of it there is to be seen (0: none).</summary>
    internal Vector3 BiteAt;
    internal Quaternion BiteTurn=Quaternion.Identity;
    internal long BiteBy;internal Vector3 BiteOn;                // (on which fork, where on that)
    internal float BiteShown,BitePulled;                       // (Pulled: noodles, how far they've been drawn in: metres)
    internal float RoseTo=1;                                   // (a rose in the teeth: which side its head's to)
    internal int PeelBy=1;                                     // (a banana: which side of it was pulled down first)
    /// <summary>A phone: where on it the thumb of the hand that has it is to be (its own metres, the pad), how much of that (0: as it's held).</summary>
    internal Vector3 ThumbAt;internal float ThumbOn;
    /// <summary>...how far along it that hand has slid from where it has it else (its own metres).</summary>
    internal Vector3 HandOver;
    /// <summary>...and how far it lies over to the thumb in it (radians).</summary>
    internal float Tipped;
    /// <summary>Where its holder has it further off while it's used, turned how: the chest's own way, an arm's length each.</summary>
    internal Vector3 Moved;internal Quaternion Turned=Quaternion.Identity;
    /// <summary>Where it's being worked at (a spatula: the one that's to be turned). Null: nowhere told.</summary>
    internal Vector3? WorkAt;
    internal long Pot;internal Vector3 PotAt;                  // (a ladle: the pot it's been in, where)
}
