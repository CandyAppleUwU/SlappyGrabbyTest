using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>What the party pack's things are as they fall: a ball, or a box as big as they are. What isn't here doesn't fall about.</summary>
internal static class PartyShapes {
    private static readonly Dictionary<string, (Vector3 Half, Vector3 Middle, float Mass, string Made)> all = new() {
        ["stein"] = (new(.0525f, .0525f, .0985f), new(0, 0, .0985f), 1.2f, "wood"), ["tankard"] = (new(.050f, .050f, .0695f), new(0, 0, .0695f), .55f, "metal"), ["woodmug"] = (new(.0517f, .0530f, .0730f), new(0, 0, .0730f), .50f, "wood"),
        ["noodles"] = (new(.0460f, .0460f, .0525f), new(0, 0, .0525f), .25f, "wood"), ["fork"] = (new(.0110f, .0040f, .0950f), new(0, 0, -.004f), .05f, "metal"), ["soupspoon"] = (new(.0180f, .0050f, .0880f), new(0, 0, -.012f), .05f, "metal"),
        ["chopsticks"] = (new(.0080f, .0045f, .1100f), new(0, 0, .010f), .02f, "wood"), ["ladle"] = (new(.0360f, .0360f, .1500f), new(0, 0, .120f), .18f, "metal"), ["spatula"] = (new(.0400f, .0200f, .2150f), new(0, .012f, .105f), .22f, "metal"),
        ["carrot"] = (new(.0135f, .0135f, .0900f), new(0, 0, .070f), .08f, "food"), ["nugget"] = (new(.0280f, .0110f, .0270f), new(0, 0, .023f), .02f, "food"), ["nuggets"] = (new(.0580f, .0310f, .0430f), new(0, 0, .0430f), .16f, "wood"),
        ["rose"] = (new(.0260f, .0260f, .1650f), new(0, 0, .170f), .03f, "food"), ["flipphone"] = (new(.0240f, .0125f, .0460f), new(0, 0, -.045f), .11f, "wood"), ["phone"] = (new(.0381f, .0070f, .0760f), default, .19f, "wood"), ["handcuffs"] = (new(.1150f, .0360f, .0080f), default, .30f, "metal"),
    };
    private static readonly Dictionary<(string, int), Tumble.Shape> made = new();
    internal const float Tennis = .0335f, Snow = .0400f, Tomato = .0320f;

    internal static Tumble.Shape? Of(string type, float size) {
        lock(made) {
            if(made.TryGetValue((type, (int)(size * 100)), out var had)) return had;
            Tumble.Shape? shape = type switch {
                "tennisball" => Tumble.Ball(Tennis * size, .058f, .74f, .60f, "ball").ComesBack(), "snowball" => Tumble.Ball(Snow * size, .12f, .05f, .8f, "food"), "tomato" => Tumble.Ball(Tomato * size, .12f, .12f, .7f, "food"),
                _ => all.TryGetValue(type, out var l) ? Tumble.Shape.Make(Array.Empty<Vector2>(), l.Half * size, l.Middle * size, l.Mass, .18f, .55f, l.Made) : null,
            };
            if(shape != null) made[(type, (int)(size * 100))] = shape;
            return shape;
        }
    }
}
