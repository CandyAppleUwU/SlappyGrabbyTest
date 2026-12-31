using System;

namespace SlappyProps;

/// <summary>What only a pool, a float, a sauna, a fire, a dining table and what goes with them say of themselves in the catalog.</summary>
public sealed class GardenRig {
    /// <summary>A tub that isn't the round one: how far out its side is, its inner edge, where its bench begins; how square it is (0: round); its outside.</summary>
    public float[] Tub { get; set; } = [];
    /// <summary>...the bones its foam's on: along the side, out in the middle.</summary>
    public int[] Foam { get; set; } = [];
    /// <summary>A pool: half how long, half how wide, how round its corners are, how thick its side is.</summary>
    public float[] Basin { get; set; } = [];
    /// <summary>...where each bone of its water is (from bone 2 on).</summary>
    public float[][] Waves { get; set; } = [];
    /// <summary>What's only there while it's lit: that bone.</summary>
    public int Glows { get; set; }
    /// <summary>A float: how it has whoever's on it (ring, flat, back, tray).</summary>
    public string Carries { get; set; } = string.Empty;
    /// <summary>...their hips, how high what's under them is, how far up their head is, a pillow there. A second one's.</summary>
    public float[] On { get; set; } = [];
    public float[] On2 { get; set; } = [];
    /// <summary>How far out it goes from its middle.</summary>
    public float Reach { get; set; }
    /// <summary>A sauna: how wide it is inside (half), how long (half), how high its middle, its floor.</summary>
    public float[] Room { get; set; } = [];
    public float[] Stones { get; set; } = [];
    public float[] Bucket { get; set; } = [];
    public float[] Ladle { get; set; } = [];
    public float[] Hatch { get; set; } = [];
    /// <summary>A fire: its middle. Logs that go on it later: the bone, where each lies.</summary>
    public float[] Fire { get; set; } = [];
    public float[][] Logs { get; set; } = [];
    /// <summary>A dining table: how high, how wide, how long one end of it is, a leaf.</summary>
    public float[] Top { get; set; } = [];
    /// <summary>A blanket: how wide, how long, how many joints across.</summary>
    public float[] Cloth { get; set; } = [];
    public float Length { get; set; }
    /// <summary>A lounger: how far up its back is, radians.</summary>
    public float Recline { get; set; }

    /// <summary>Whoever's on it lies, or hangs in it: not sat as on a chair.</summary>
    public bool Lounges => Recline > 0 || Carries is "ring" or "flat" or "back";

    // ---- what kinds of prop there are of these
    /// <summary>Put up where it's to stand, never in a hand. (A blanket: round somebody)</summary>
    public static bool Fixture(string kind) => kind is "swim" or "float" or "sauna" or "campfire" or "strings" or "dining" or "blanket";
    /// <summary>It can be lit, or switched on.</summary>
    public static bool Lights(string kind) => kind is "swim" or "sauna" or "campfire" or "strings";
    /// <summary>How many ways each can be (Prop.Pose): what they mean is its own (TubLook, PoolLook, DinnerLaid).</summary>
    public static int Poses(string kind) => kind switch { "seat" => 8, "swim" => 16, "sauna" => 4, "dining" => 8, "strings" or "blanket" => 2, _ => 1 };
}
