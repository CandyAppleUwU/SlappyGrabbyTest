using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;
using static SlappyProps.PropTurns;

namespace GrabbySlappy;

/// <summary>What came with the party pack: how each is held, how it lies, what it sounds like put down. One place for all of it: the older lists ask here first.</summary>
internal static class PartyKinds {
    /// <summary>One held as another is: the arm it's drunk by, how it's carried.</summary>
    internal static string Like(string type) => type is "rp_stein" or "rp_tankard" or "rp_woodmug" ? "rp_mug" : type;
    internal static readonly string[] Alike = ["rp_stein", "rp_tankard", "rp_woodmug"];

    private const float Pen = 1.95f;                          // (how a fork's held, a spoon, chopsticks: as a pen is. Radians, from straight up past the thumb)
    private static RpHow Eared(float thick, float d) => new(RpHoldKind.Wrap, thick, Turned: 82, OverX: .991f * d, OverY: -.135f * d);
    internal static RpHow? How(string type) => type switch {
        "rp_stein" => Eared(.0088f, .0945f), "rp_tankard" => Eared(.0052f, .0790f), "rp_woodmug" => Eared(.0085f, .0850f),
        "rp_bowl" => new(RpHoldKind.Palm, .0350f), "rp_pot" => new(RpHoldKind.Wrap, .0075f, Barred: true), "rp_ladle" => new(RpHoldKind.Wrap, .0046f, Lean: -.60f),
        "rp_noodles" => new(RpHoldKind.Wrap, .0415f), "rp_cake_choc" or "rp_cake_berry" or "rp_cake_lemon" or "rp_plate" => new(RpHoldKind.Palm, .0860f),
        "rp_tray_round" => new(RpHoldKind.Palm, .1550f), "rp_tray_wood" => new(RpHoldKind.Palm, .1300f), "rp_laptop" => new(RpHoldKind.Clutch, .0210f, true, OverX: .1620f, Barred: true),
        "rp_fork" or "rp_soupspoon" => new(RpHoldKind.Tips, .0032f, Lean: Pen), "rp_chopsticks" => new(RpHoldKind.Tips, .0046f, Lean: Pen), "rp_spatula" => new(RpHoldKind.Wrap, .0125f, Lean: .90f),
        "rp_tomato" => new(RpHoldKind.Wrap, .0340f), "rp_carrot" => new(RpHoldKind.Wrap, .0125f), "rp_banana" => new(RpHoldKind.Wrap, .0182f), "rp_nugget" => new(RpHoldKind.Slab, .0092f, true, Points: true, Front: true), "rp_nuggets" => new(RpHoldKind.Slab, .0290f, true),
        "rp_snowball" => new(RpHoldKind.Wrap, .0385f), "rp_tennisball" => new(RpHoldKind.Wrap, .0325f), "rp_rose" => new(RpHoldKind.Tips, .0026f, Lean: 1.10f),
        "rp_candle" => new(RpHoldKind.Palm, .0520f), "rp_candles" => new(RpHoldKind.Palm, .0700f), "rp_partyballoon" or "rp_heartballoon" => new(RpHoldKind.Wrap, .0030f),
        "rp_flipphone" => new(RpHoldKind.Box, .0240f, true, Lean: .75f, Cant: .70f), "rp_phone" => new(RpHoldKind.Box, .0381f, true, Lean: .75f, Cant: .70f), "rp_handcuffs" => new(RpHoldKind.Tips, .0050f, Barred: true),
        _ => null,
    };

    // (a fork as it's only held: its end ahead, up and in)
    private static readonly Quaternion Ready = Onto(Vector3.UnitZ, -Vector3.UnitY, Vector3.Normalize(new(-.89f, .42f, .16f)), Vector3.UnitY);   // (across before them, its end up: there no wrist minds it)

    // (a slice: its point toward them; a cup of noodles: open on their side, its lid folded back over the far one. As it's eaten - else it turned round in the hand first)
    private static readonly Quaternion ToThem = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) * Upright);

    // (a phone: its screen up at their eyes, as a hand has one with its wrist straight)
    private static readonly Quaternion Glanced = Onto(Vector3.UnitZ, -Vector3.UnitY, Vector3.Normalize(new(-.10f, .75f, .65f)), new(-.10f, .65f, -.75f));

    // (a candlestick: its ring by the thumb)
    private static readonly Quaternion RingIn = Onto(Vector3.UnitZ, -Vector3.UnitY, Vector3.UnitY, new(-.80f, 0, .60f));

    // (a shut laptop: down at the side, on its end in the fingers, its lid outward)
    private static readonly Quaternion Carried = Onto(Vector3.UnitZ, -Vector3.UnitY, Vector3.UnitX, -Vector3.UnitZ);

    /// <summary>Where what's only held is held (off the shoulder, arm lengths, x to its own side), how it's turned there: TwoHands.Idle has the older ones.</summary>
    internal static readonly Dictionary<string, (Vector3 At, Quaternion Turn)> Idle = new() {
        ["rp_bowl"] = (new(.030f, -.400f, .590f), ToThem), ["rp_cake_choc"] = (new(.030f, -.400f, .600f), ToThem), ["rp_cake_berry"] = (new(.030f, -.400f, .600f), ToThem), ["rp_cake_lemon"] = (new(.030f, -.400f, .600f), ToThem),
        ["rp_plate"] = (new(.030f, -.400f, .600f), ToThem), ["rp_tray_round"] = (new(.060f, -.330f, .660f), ToThem), ["rp_tray_wood"] = (new(-.020f, -.360f, .640f), ToThem), ["rp_laptop"] = (new(.240f, -.740f, .060f), Carried),
        ["rp_noodles"] = (new(.030f, -.400f, .600f), ToThem), ["rp_nuggets"] = (new(.030f, -.400f, .600f), Upright), ["rp_candles"] = (new(.030f, -.400f, .620f), ToThem), ["rp_candle"] = (new(.030f, -.400f, .600f), RingIn),
        ["rp_fork"] = (new(.060f, -.420f, .560f), Ready), ["rp_soupspoon"] = (new(.060f, -.420f, .560f), Ready), ["rp_chopsticks"] = (new(.060f, -.420f, .560f), Ready), ["rp_spatula"] = (new(.060f, -.440f, .600f), Onto(Vector3.UnitZ, Vector3.UnitY, Vector3.Normalize(new(-.15f, .64f, .75f)), Vector3.UnitY)), ["rp_ladle"] = (new(.060f, -.420f, .620f), Onto(Vector3.UnitZ, Vector3.UnitY, Vector3.Normalize(new(.05f, .84f, -.54f)), -Vector3.UnitZ)),
        ["rp_pot"] = (new(.400f, -1.080f, .100f), new(-.5042f, .4957f, .4957f, .5042f)),
        ["rp_tomato"] = (new(.030f, -.400f, .600f), Upright), ["rp_carrot"] = (new(.030f, -.400f, .600f), Upright), ["rp_banana"] = (new(.030f, -.420f, .580f), Upright), ["rp_nugget"] = (new(.030f, -.350f, .620f), Ahead(2, 26)),
        ["rp_snowball"] = (new(.040f, -.420f, .580f), Upright), ["rp_tennisball"] = (new(.040f, -.420f, .580f), Upright), ["rp_rose"] = (new(.050f, -.340f, .560f), Onto(Vector3.UnitZ, -Vector3.UnitY, Vector3.Normalize(new(-.30f, .86f, .42f)), new(.10f, -.40f, .90f))),
        ["rp_handcuffs"] = (new(.050f, -.260f, .610f), Onto(Vector3.UnitZ, -Vector3.UnitY, Vector3.Normalize(new(-.50f, 0, .87f)), new(-.87f, 0, -.50f))),
        ["rp_partyballoon"] = (new(.080f, -.320f, .560f), Upright), ["rp_heartballoon"] = (new(.080f, -.320f, .560f), Upright), ["rp_flipphone"] = (new(-.100f, -.380f, .580f), Glanced), ["rp_phone"] = (new(-.100f, -.380f, .580f), Glanced),
    };

    /// <summary>Which way round it lies easiest as it's put down, for a right hand (degrees off facing them): RpEasy.cs.</summary>
    internal static float? Lies(string type) => type switch {
        "rp_fork" or "rp_soupspoon" or "rp_chopsticks" => -120, "rp_spatula" or "rp_ladle" => 158, "rp_carrot" or "rp_banana" => -168, "rp_nugget" => -172, "rp_flipphone" or "rp_phone" => 168, "rp_rose" => -90,
        // (what stands: as it's held - a mug's ear, a candlestick's ring by the hand, a pot's handle along it. Turned to them first, it spun round in the hand)
        "rp_stein" or "rp_tankard" or "rp_woodmug" => -80, "rp_candle" => -125, "rp_pot" => 90, "rp_nuggets" => 180, "rp_handcuffs" => -150,
        _ => null,
    };

    /// <summary>Put down on the floor, on something low: they bend down with it. (The older ones are let go of from as far as an arm gets.)</summary>
    internal static bool Bends(string type) => Idle.ContainsKey(type) || Array.IndexOf(Alike, type) >= 0;

    /// <summary>What it sounds like dropped: which clips, how many, how loud.</summary>
    internal static (string Name, int Many, float Loud)? Knock(string type) => type switch {
        "rp_tomato" or "rp_carrot" or "rp_banana" or "rp_nugget" => ("rp_knock_food_", 3, .9f), "rp_nuggets" or "rp_noodles" => ("rp_knock_bag_", 2, .9f),
        "rp_fork" or "rp_soupspoon" or "rp_ladle" or "rp_spatula" or "rp_handcuffs" or "rp_tankard" or "rp_pot" or "rp_tray_round" => ("rp_knock_metal_", 2, 1), "rp_woodmug" or "rp_tray_wood" or "rp_chopsticks" => ("rp_knock_wood_", 3, .8f), "rp_flipphone" or "rp_phone" or "rp_laptop" => ("rp_knock_wood_", 2, .6f),
        _ => null,
    };
    /// <summary>Put down: glass and china 2, what else has some weight 1, nothing to hear 0. Null: not one of these.</summary>
    internal static int? Put(string type) => type switch {
        "rp_stein" or "rp_bowl" or "rp_plate" or "rp_cake_choc" or "rp_cake_berry" or "rp_cake_lemon" => 2,
        "rp_tankard" or "rp_woodmug" or "rp_pot" or "rp_tray_round" or "rp_tray_wood" or "rp_laptop" or "rp_flipphone" or "rp_phone" or "rp_candle" or "rp_candles" or "rp_noodles" or "rp_nuggets" or "rp_tomato" or "rp_ladle" or "rp_spatula" or "rp_handcuffs" => 1,
        _ => null,
    };
}
